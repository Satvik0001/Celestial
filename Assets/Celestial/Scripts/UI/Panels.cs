using System;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace Celestial
{
    // Portrait layout units. Coordinates are measured from top centre.
    public sealed class Panels : IDisposable
    {
        public static Color Hex(string value) => ColorUtility.TryParseHtmlString("#" + value, out var c) ? c : Color.white;
        public static Color Fade(Color c, float opacity) { c.a = opacity; return c; }
        public static readonly Color Navy = Hex("191B39"), Muted = Hex("BBBBD8"), Panel = Hex("282946"), Gold = Hex("F4DAB3");
        readonly Font font = Resources.Load<Font>("Inter-Regular");
        readonly Texture2D circle;
        readonly Sprite pill;
        readonly Action tap;
        public SkyTheme Theme { get; set; }
        public bool Motion { get; set; }
        public Color Ink => Theme.ink;
        public Color Accent => Theme.accent;
        public float Height { get; set; }
        public RectTransform Root { get; set; }

        public Panels(Action onTap, Sprite shape=null, Font typeface=null)
        {
            tap = onTap;
            if (typeface) font=typeface;
            if (shape) { pill=shape; return; }
            circle = new Texture2D(96,96,TextureFormat.RGBA32,false) { wrapMode = TextureWrapMode.Clamp };
            var pixels = new Color32[96*96];
            for (int y=0;y<96;y++) for (int x=0;x<96;x++)
            {
                float a = Mathf.Clamp01(47.8f - new Vector2(x-47.5f,y-47.5f).magnitude);
                pixels[y*96+x] = new Color(1,1,1,a);
            }
            circle.SetPixels32(pixels);
            circle.Apply(false,true);
            pill = Sprite.Create(circle,new Rect(0,0,96,96),Vector2.one*.5f,100,0,SpriteMeshType.FullRect,new Vector4(47,47,47,47));
        }

        public Sprite Shape => pill;
        public void Dispose() { if (circle && Application.isPlaying) { Object.Destroy(pill); Object.Destroy(circle); } }

        public static T Ensure<T>(GameObject obj) where T:Component =>
            obj.TryGetComponent<T>(out var component) ? component : obj.AddComponent<T>();

        public static RectTransform Node(string name, Transform parent, float x, float y, float w, float h,string key=null)
        {
            var page=parent.GetComponentInParent<ScreenLayout>(true);
            key ??= name;
            var r=page ? page.Take(parent,key) : null;
            if (!r)
            {
                r = (RectTransform)new GameObject(name,typeof(RectTransform)).transform;
                r.SetParent(parent,false);
                r.gameObject.layer = 5;
                r.anchorMin = r.anchorMax = new Vector2(.5f,1);
                if (page) page.Register(parent,key,r);
            }
            r.sizeDelta = new Vector2(w,h);
            r.anchoredPosition = new Vector2(x,-y);
            return r;
        }
        public static void Stretch(RectTransform r)
        {
            r.anchorMin = Vector2.zero;
            r.anchorMax = Vector2.one;
            r.offsetMin = r.offsetMax = Vector2.zero;
        }

        public Image Box(Transform parent,float x,float y,float w,float h,Color color,float radius=18,string key=null)
        {
            var rect=Node("Surface",parent,x,y,w,h,key);
            if (rect.TryGetComponent<Image>(out var existing)) { existing.color=color; return existing; }
            var im=rect.gameObject.AddComponent<Image>();
            im.color=color;
            im.raycastTarget=false;
            if (radius>0 && w>0 && h>0)
            {
                im.sprite=pill;
                im.type=Image.Type.Sliced;
                im.pixelsPerUnitMultiplier=47f/Mathf.Min(radius,h*.5f,w*.5f);
            }
            return im;
        }

        public Text Label(string value,float y,int size,Color color,float x=0,float w=348,float h=32,
            Transform parent=null,TextAnchor anchor=TextAnchor.MiddleCenter,bool bold=false,string key=null)
        {
            var rect=Node("Text",parent?parent:Root,x,y,w,h,key);
            if (rect.TryGetComponent<Text>(out var existing))
            {
                existing.text=value;
                existing.color=color;
                return existing;
            }
            var t=rect.gameObject.AddComponent<Text>();
            t.font=font;
            t.fontSize=size;
            t.fontStyle=bold?FontStyle.Bold:FontStyle.Normal;
            t.lineSpacing=1.12f;
            t.alignment=anchor;
            t.color=color;
            t.raycastTarget=false;
            t.supportRichText=false;
            t.text=value;
            return t;
        }

        public RawImage Art(string name,float x,float y,float width,Transform parent=null)
        {
            var tex=Resources.Load<Texture2D>("Sky/"+name);
            var rect=Node(name,parent?parent:Root,x,y,width,width*tex.height/tex.width);
            if (rect.TryGetComponent<RawImage>(out var existing)) return existing;
            var image=rect.gameObject.AddComponent<RawImage>();
            image.texture=tex;
            image.raycastTarget=false;
            return image;
        }

        public Glyph Icon(Mark mark,Transform parent,float x,float y,float size,Color color)
        {
            var icon=Ensure<Glyph>(Node(mark.ToString(),parent,x,y,size,size,"Icon").gameObject);
            if (icon.shape!=mark) icon.SetVerticesDirty();
            icon.shape=mark;
            icon.raycastTarget=false;
            icon.color=color;
            return icon;
        }

        public SoftButton Button(string name, float x,float y,float w,float h,Action act,
            Color? fill=null,float radius=24, Transform parent=null,string key=null)
        {
            var image=Box(parent?parent:Root,x,y,w,h,fill??Color.clear,radius,"Button "+(key??name));
            if (!image.TryGetComponent<SoftButton>(out var button))
            {
                image.name=name;
                image.raycastTarget=true;
                button=image.gameObject.AddComponent<SoftButton>();
                button.targetGraphic=image;
                button.navigation = new Navigation { mode = Navigation.Mode.None };
            }
            button.onClick.RemoveAllListeners();
            button.motion=Motion;
            button.onClick.AddListener(()=>{ if (button.isActiveAndEnabled) { tap(); act(); } });
            return button;
        }

        public SoftButton Round(Mark mark,float x,float y,Action act,bool surface=true)
        {
            var b=Button(mark.ToString(),x,y,46,46,act,surface?Fade(Panel,.85f):Color.clear);
            Icon(mark,b.transform,0,23,22,Ink);
            return b;
        }

        public SoftButton Choice(string title,float y,Action act,bool primary=false,float width=286,string key=null)
        {
            var b=Button(title,0,y,width,54,act,primary?Accent:Panel,27,key:key);
            if (primary) Ensure<ButtonLight>(b.gameObject);
            Label(title,27,17,primary?Navy:Ink,0,width-18,33,b.transform,bold:primary);
            return b;
        }

        public void Header(string title,Action back)
        {
            Round(Mark.Back,-151,40,back);
            Label(title,40,22,Ink,0,236,41,bold:true);
        }

        public SoftButton Dock(Mark mark,string title,float x,float y,Action act, bool enabled=true)
        {
            var b=Button(title,x,y,98,72,act);
            var ink = enabled ? Ink : Fade(Ink,.39f);
            b.interactable=enabled;
            Icon(mark,b.transform,0,24,24,enabled ? Accent : ink);
            Label(title,54,13,ink,0,98,23,b.transform);
            return b;
        }
    }
}
