using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Celestial
{
    // One binding table per screen. References survive renaming and sibling reordering.
    // Only live data and the responsive portion of each RectTransform are recalculated.
    public sealed class ScreenLayout : MonoBehaviour
    {
        [Serializable]
        sealed class Slot
        {
            public Transform parent;
            public string key;
            public RectTransform rect;
            public Vector2 position, size;
            public Color tint;
            public string caption;
            public Mark mark;
            [NonSerialized] public bool used, visible, customTint, customCaption, customMark;
            [NonSerialized] public Graphic graphic;
            [NonSerialized] public Vector2 offset, resize;
            [NonSerialized] public Color editedTint;
            [NonSerialized] public string editedCaption;
            [NonSerialized] public Mark editedMark;

            public void ReadEdits()
            {
                visible=rect.gameObject.activeSelf;
                offset=rect.anchoredPosition-position;
                resize=rect.sizeDelta-size;
                graphic=rect.GetComponent<Graphic>();
                if (!graphic) return;
                editedTint=graphic.color;
                customTint=editedTint!=tint;
                if (graphic is Text label)
                {
                    editedCaption=label.text;
                    customCaption=editedCaption!=caption;
                }
                if (graphic is Glyph icon)
                {
                    editedMark=icon.shape;
                    customMark=editedMark!=mark;
                }
            }

            public void ApplyEdits()
            {
                if (!used) { rect.gameObject.SetActive(false); return; }
                if (offset!=Vector2.zero) rect.anchoredPosition+=offset;
                if (resize!=Vector2.zero) rect.sizeDelta+=resize;
                if (customTint) graphic.color=editedTint;
                if (customCaption) ((Text)graphic).text=editedCaption;
                if (customMark) ((Glyph)graphic).shape=editedMark;
            }
        }

        [SerializeField,HideInInspector] List<Slot> slots=new();
        readonly Dictionary<(Transform,string),List<Slot>> lookup=new();
        readonly List<GameObject> transient=new();
        bool initialized;
        public float Opacity { get; private set; } = 1;
        public RectTransform Root => (RectTransform)transform;

        public void Begin(float height)
        {
            if (!initialized)
            {
                foreach (var slot in slots)
                {
                    if (!slot.rect) continue;
                    slot.ReadEdits();
                    var id=(slot.parent,slot.key);
                    if (!lookup.TryGetValue(id,out var list)) lookup[id]=list=new List<Slot>();
                    list.Add(slot);
                }
                initialized=true;
            }
            foreach (var slot in slots) slot.used=false;
            Root.sizeDelta=new Vector2(Root.sizeDelta.x,height+heightDelta);
            Root.anchoredPosition=new Vector2(Root.anchoredPosition.x,-height*.5f+verticalOffset);
            gameObject.SetActive(true);
        }

        float heightDelta, verticalOffset;
        public void Prepare(float referenceHeight)
        {
            if (TryGetComponent<CanvasGroup>(out var group)) Opacity=group.alpha;
            heightDelta=Root.sizeDelta.y-referenceHeight;
            verticalOffset=Root.anchoredPosition.y+referenceHeight*.5f;
            gameObject.SetActive(false);
        }

        public RectTransform Take(Transform parent,string key)
        {
            if (!lookup.TryGetValue((parent,key),out var list)) return null;
            foreach (var slot in list)
            {
                if (slot.used || !slot.rect) continue;
                slot.used=true;
                slot.rect.gameObject.SetActive(slot.visible);
                return slot.rect;
            }
            return null;
        }

        public void Register(Transform parent,string key,RectTransform rect)
        {
#if UNITY_EDITOR
            if (!Application.isPlaying)
            {
                slots.Add(new Slot {parent=parent,key=key,rect=rect});
                return;
            }
#endif
            transient.Add(rect.gameObject);
        }

        public void Finish()
        {
            if (!Application.isPlaying) return;
            foreach (var slot in slots) if (slot.rect) slot.ApplyEdits();
        }

        public void Hide()
        {
            gameObject.SetActive(false);
            foreach (var extra in transient)
                if (extra) { extra.SetActive(false); Destroy(extra); }
            transient.Clear();
        }

#if UNITY_EDITOR
        public void Capture()
        {
            foreach (var slot in slots)
            {
                var rect=slot.rect;
                slot.position=rect.anchoredPosition;
                slot.size=rect.sizeDelta;
                var graphic=rect.GetComponent<Graphic>();
                if (!graphic) continue;
                slot.tint=graphic.color;
                if (graphic is Glyph glyph) slot.mark=glyph.shape;
                if (graphic is Text label)
                {
                    slot.caption=label.text;
                    var line=label.text.Replace('\n',' ').Trim();
                    rect.name=line.Length>40 ? line.Substring(0,40)+"…" : line.Length==0 ? "Live value" : line;
                }
                if (rect.name=="Surface")
                    rect.name=rect.TryGetComponent<Slider>(out _) ? "Slider" :
                        rect.sizeDelta.x<=2 || rect.sizeDelta.y<=2 ? "Divider" : "Panel";
            }
        }
#endif
    }
}
