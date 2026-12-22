using UnityEngine;
using UnityEngine.UI;

namespace Celestial
{
    /// <summary>One star figure, uniformly scaled to fit a thumbnail, result panel or sky chart.</summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class StarChart : MaskableGraphic
    {
        public const int ChartCount = StarAtlas.Count;
        [SerializeField] private int index, collected;
        [SerializeField] private Color accent;
        private float elapsed = 2;
        [SerializeField] private bool detail;
        public static string Title(int index) => StarAtlas.Get(index).title;

        public void Show(int index, int stars, bool animate, Color accent, bool detail = false)
        {
            this.index=index;
            this.accent=accent;
            this.detail=detail;
            collected=Mathf.Clamp(stars,0,5);
            elapsed=animate ? 0 : 2;
            raycastTarget=false;
            SetVerticesDirty();
        }

        private void Update()
        {
            if (elapsed>=1.4f) return;
            elapsed+=Time.unscaledDeltaTime;
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            Rect r=rectTransform.rect;
            if (r.height<=0 || r.width<=0) return;
            var def=StarAtlas.Get(index);
            int count=def.points.Length;
            int lit=Mathf.CeilToInt(count*collected/5f);
            float h=Mathf.Min(r.height,r.width);
            float scale=.83f*Mathf.Min(r.width/Mathf.Max(.0001f,def.size.x),r.height/Mathf.Max(.0001f,def.size.y));
            float radius=Mathf.Clamp(h*.034f,2.5f,6f);
            Vector2 Position(int i) => r.center+def.points[i]*scale;
            float Delay(int i) => .46f*i/count;
            for(int e=0;e<def.edges.Length;e+=2)
            {
                int ia=def.edges[e],ib=def.edges[e+1];
                Vector2 a=Position(ia),b=Position(ib);
                bool earned=ia<lit && ib<lit;
                float t=Mathf.SmoothStep(0,1,(elapsed-.27f-Delay(Mathf.Max(ia,ib)))/.42f);
                Line(vh,a,Vector2.Lerp(a,b,t),detail?1.35f:1f,WithAlpha(accent,t*(earned?.86f:detail?.60f:.36f)));
            }
            for(int i=0;i<count;i++)
            {
                Vector2 target=Position(i);
                float value=Mathf.InverseLerp(6,-.5f,def.stars[i].mag);
                float size=radius*Mathf.Lerp(.48f,1.42f,value);
                bool earned=i<lit;
                float t=Mathf.SmoothStep(0,1,(elapsed-Delay(i))/.5f);
                Vector2 start=r.center+new Vector2((target.x-r.center.x)*.6f,-h*.45f);
                Vector2 p=Vector2.Lerp(start,target,t)+Vector2.up*Mathf.Sin(t*Mathf.PI)*h*.09f;
                Color hue=detail && def.focus==i ? Panels.Gold : earned ? Color.Lerp(accent,Color.white,.4f) :
                    Color.Lerp(accent,Color.white,.65f);
                float alpha=earned || detail ? 1 : .76f;
                Disc(vh,p,size*2.9f,WithAlpha(hue,(earned?.31f:.14f)*t));
                Diamond(vh,p,size*(1+Mathf.Sin(t*Mathf.PI)*.5f),WithAlpha(hue,t*alpha));
                if(detail && i==def.focus)
                {
                    Vector2 prev=p+Vector2.right*13;
                    for(int k=1;k<=36;k++)
                    {
                        float a=k*Mathf.PI/18;
                        Vector2 next=p+new Vector2(Mathf.Cos(a),Mathf.Sin(a))*13;
                        Line(vh,prev,next,1,WithAlpha(Panels.Gold,.85f*t));
                        prev=next;
                    }
                }
            }
        }

        private static Color WithAlpha(Color c, float alpha) { c.a = alpha; return c; }
        private static void Line(VertexHelper vh, Vector2 a, Vector2 b, float width, Color c)
        {
            if ((b-a).sqrMagnitude < .001f) return;
            Vector2 n = new Vector2(a.y-b.y,b.x-a.x).normalized * width * .5f;
            int i = vh.currentVertCount;
            vh.AddVert(a+n,c,Vector2.zero); vh.AddVert(a-n,c,Vector2.zero);
            vh.AddVert(b-n,c,Vector2.zero); vh.AddVert(b+n,c,Vector2.zero);
            vh.AddTriangle(i,i+1,i+2); vh.AddTriangle(i,i+2,i+3);
        }

        private static void Disc(VertexHelper vh, Vector2 p, float size, Color c)
        {
            int center = vh.currentVertCount;
            vh.AddVert(p,c,Vector2.zero);
            for (int i=0;i<=20;i++)
            {
                float t=i*Mathf.PI*2/20;
                Vector2 n=new(Mathf.Cos(t),Mathf.Sin(t));
                vh.AddVert(p+n*size,WithAlpha(c,0),Vector2.zero);
                if (i>0) vh.AddTriangle(center,center+i,center+i+1);
            }
        }

        private static void Diamond(VertexHelper vh, Vector2 p, float size, Color c)
        {
            int center=vh.currentVertCount;
            vh.AddVert(p,c,Vector2.zero);
            for (int i=0;i<=8;i++)
            {
                float angle=i*Mathf.PI/4;
                float r=size*(i%2==0?1:.29f);
                Vector2 n=new(Mathf.Cos(angle),Mathf.Sin(angle));
                vh.AddVert(p+n*r,c,Vector2.zero);
                vh.AddVert(p+n*(r+size*.17f),WithAlpha(c,0),Vector2.zero);
                if (i==0) continue;
                int a=center+1+(i-1)*2;
                vh.AddTriangle(center,a,a+2); vh.AddTriangle(a,a+1,a+2); vh.AddTriangle(a+1,a+3,a+2);
            }
        }
    }
}
