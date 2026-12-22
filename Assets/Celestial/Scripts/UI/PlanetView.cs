using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Celestial
{
    // Surface and ice rotate about the same axis, with a stable viewing angle.
    [RequireComponent(typeof(RawImage))]
    public sealed class PlanetView : MonoBehaviour, IPointerDownHandler, IPointerUpHandler,
        IDragHandler, IEndDragHandler, IScrollHandler
    {
        static readonly int Rotation = Shader.PropertyToID("_Turns");
        static readonly int RingRotation = Shader.PropertyToID("_RingTurns");
        [SerializeField, Range(0,.95f)] float ringSpeed = .4f;
        [SerializeField, Min(1)] float secondsPerTurn = 40;
        [SerializeField, Range(.1f,2)] float dragSensitivity = .68f;
        float ringTurns;
        bool hasRings;
        Material surface;
        RectTransform bounds;
        float idle, inertia, lastTime, motion;
        int? owner;
        bool? horizontal;
        Vector2 lastPoint;
        public float Turns { get; private set; }

        public static PlanetView Create(Transform parent,float x,float y,float width,SkyTheme theme,
            float motion,bool interactive=true)
        {
            var rect=Panels.Node("Planet",parent,x,y,width,width*2.36f/3.7f);
            var image=Panels.Ensure<RawImage>(rect.gameObject);
            var view=Panels.Ensure<PlanetView>(rect.gameObject);
            view.bounds=rect;
            view.ringTurns=view.Turns=view.inertia=0;
            view.motion=motion;
            view.idle=motion*theme.animationSpeed/view.secondsPerTurn;
            image.raycastTarget=interactive;
            var shader=Resources.Load<Shader>("Planet");
            if (!shader || !shader.isSupported)
            {
                image.texture=Resources.Load<Texture2D>("Sky/Orbit");
                image.raycastTarget=false;
                view.enabled=false;
                return view;
            }
            image.texture=theme.PlanetMap;
            if (!view.surface) view.surface=new Material(shader);
            image.material=view.surface;
            view.surface.SetColor("_Cool",theme.clouds);
            view.surface.SetColor("_Warm",theme.bands);
            view.surface.SetColor("_Ring",theme.rings);
            view.surface.SetFloat("_Strength",theme.recolour*.10f);
            var band=theme.PlanetBand;
            float angle=theme.tilt*Mathf.Deg2Rad;
            view.surface.SetVector("_Map",new Vector4(band.x,band.y,Mathf.Cos(angle),Mathf.Sin(angle)));
            view.surface.SetFloat("_Rings",theme.ringOpacity);
            view.hasRings=theme.ringOpacity>0;
            view.Rotate(theme.initialTurn);
            view.enabled=interactive;
            return view;
        }

        void Rotate(float delta)
        {
            Turns=Mathf.Repeat(Turns+delta,1);
            surface.SetFloat(Rotation,Turns);
            if (!hasRings) return;
            // Integrate separately so crossing the globe's longitude seam never jumps the rings.
            ringTurns=Mathf.Repeat(ringTurns+delta*ringSpeed,1);
            surface.SetFloat(RingRotation,ringTurns);
        }

        void Update()
        {
            if (owner.HasValue || !surface || motion<=0) return;
            float dt=Mathf.Min(.08f,Time.unscaledDeltaTime);
            float decay=Mathf.Exp(-3.7f*dt);
            Rotate(idle*dt+inertia*(1-decay)/3.7f);
            inertia*=decay;
        }

        bool Local(PointerEventData e,out Vector2 p) =>
            RectTransformUtility.ScreenPointToLocalPointInRectangle(bounds,e.position,e.pressEventCamera,out p);

        public void OnPointerDown(PointerEventData e)
        {
            if (e.button!=PointerEventData.InputButton.Left || owner.HasValue || !Local(e,out lastPoint)) return;
            owner=e.pointerId;
            horizontal=null;
            lastTime=Time.unscaledTime;
            inertia=0;
        }

        public void OnDrag(PointerEventData e)
        {
            if (owner!=e.pointerId || !Local(e,out var p)) return;
            // Follow a horizontal flick or a vertical scroll. Normalize to the projected globe diameter.
            Vector2 d=(p-lastPoint)/bounds.rect.width;
            if (d.sqrMagnitude<=0) return;
            horizontal ??= Mathf.Abs(d.x)>=Mathf.Abs(d.y);
            float delta=(horizontal.Value ? d.x : d.y)*dragSensitivity;
            Rotate(delta);
            float dt=Mathf.Max(Time.unscaledTime-lastTime,1f/120);
            inertia=Mathf.Lerp(inertia,Mathf.Clamp(delta/dt,-1.65f,1.65f),.68f);
            lastPoint=p;
            lastTime=Time.unscaledTime;
        }

        public void OnPointerUp(PointerEventData e)
        {
            if (owner!=e.pointerId) return;
            owner=null;
            if (Time.unscaledTime-lastTime>.1f || motion<=0) inertia=0;
        }
        public void OnEndDrag(PointerEventData e) => OnPointerUp(e);
        public void OnScroll(PointerEventData e)
        {
            if (owner.HasValue) return;
            float delta=Mathf.Clamp(e.scrollDelta.y,-3,3);
            Rotate(delta*.037f);
            inertia=motion>0 ? delta*.29f : 0;
        }

        void OnDisable() { owner=null; inertia=0; }
        void OnApplicationFocus(bool focused) { if (!focused) OnDisable(); }
        void OnDestroy() { if (surface && Application.isPlaying) Destroy(surface); }
    }
}
