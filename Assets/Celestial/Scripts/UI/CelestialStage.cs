using UnityEngine;
using UnityEngine.UI;

namespace Celestial
{
    public enum Dialog { Hint, Undo, InsufficientFunds, Tutorial }

    [RequireComponent(typeof(Canvas))]
    public sealed class CelestialStage : MonoBehaviour
    {
        public const float ReferenceHeight=844;
        public RectTransform safeArea;
        public SkyBackdrop backdrop;
        public BoardGraphic board;
        public SkyBook skyBook;
        public Feedback audioRig;
        public Font typeface;
        public Sprite roundedPanel;
        public ScreenLayout[] screens;
        public ScreenLayout[] dialogs;

        public void Prepare()
        {
            foreach (var screen in screens) if (screen) screen.Prepare(ReferenceHeight);
            foreach (var dialog in dialogs) if (dialog) dialog.Prepare(ReferenceHeight);
            var canvas=GetComponent<Canvas>();
            canvas.renderMode=RenderMode.ScreenSpaceOverlay;
            transform.localScale=Vector3.one;
            if (TryGetComponent<RectMask2D>(out var mask)) mask.enabled=false;
        }

        public void CloseDialogs()
        {
            foreach (var dialog in dialogs) if (dialog && dialog.gameObject.activeSelf) dialog.Hide();
        }

        public RectTransform OpenDialog(Dialog id,float height)
        {
            CloseDialogs();
            var dialog=dialogs[(int)id];
            dialog.Begin(height);
            return dialog.Root;
        }
    }
}
