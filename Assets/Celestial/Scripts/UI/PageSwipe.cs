using System;
using UnityEngine;
using UnityEngine.EventSystems;

namespace Celestial
{
    public sealed class PageSwipe : MonoBehaviour, IDragHandler, IEndDragHandler
    {
        public Action<int> OnSwipe;
        public void OnDrag(PointerEventData data) { }
        public void OnEndDrag(PointerEventData data)
        {
            Vector2 d=data.position-data.pressPosition;
            if (Mathf.Abs(d.x)>Screen.width*.13f && Mathf.Abs(d.x)>Mathf.Abs(d.y))
                OnSwipe?.Invoke(d.x<0?1:-1);
        }
    }
}
