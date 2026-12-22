using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Celestial
{
    public sealed class SoftButton : Button
    {
        public bool motion;
        Vector3 rest;
        bool pressing;
        public override void OnPointerDown(PointerEventData data)
        {
            base.OnPointerDown(data);
            if (motion && IsInteractable() && !pressing)
            {
                rest=transform.localScale;
                pressing=true;
                transform.localScale=rest*.955f;
            }
        }
        public override void OnPointerUp(PointerEventData data)
        {
            if (pressing) transform.localScale=rest;
            pressing=false;
            base.OnPointerUp(data);
        }
        protected override void OnDisable()
        {
            if (pressing) transform.localScale=rest;
            pressing=false;
            base.OnDisable();
        }
    }
}
