using UnityEngine;
using UnityEngine.UI;

namespace Celestial
{
    /// <summary>Soft theme shading and schematic orbital arcs over the painted sky.</summary>
    public sealed class SkyGradient : MaskableGraphic
    {
        [SerializeField] private Color top, middle, bottom, orbit;
        public void Apply(Color zenith, Color horizon, Color accent, bool home, float brightness)
        {
            top = new Color(zenith.r, zenith.g, zenith.b, (home ? .10f : .03f) + (1 - brightness) * .55f);
            middle = new Color(zenith.r, zenith.g, zenith.b, (home ? .07f : 0f) + (1 - brightness) * .45f);
            Color shade = Color.Lerp(zenith, horizon, home ? 1 : .42f);
            bottom = new Color(shade.r, shade.g, shade.b, home ? .18f + (1 - brightness) * .5f : .2f);
            orbit = new Color(accent.r, accent.g, accent.b, home ? .035f : 0);
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            Rect r = rectTransform.rect;
            Vector2 Point(float x, float y) => new(r.xMin + x * r.width, r.yMin + y * r.height);
            for (int i = 0; i < 4; i++)
            {
                float y = i switch { 0 => 0, 1 => .18f, 2 => .45f, _ => 1 };
                Color c = i switch { 0 => bottom, 1 => Color.Lerp(bottom, middle, .25f), 2 => middle, _ => top };
                int v = vh.currentVertCount;
                vh.AddVert(Point(0, y), c, Vector2.zero);
                vh.AddVert(Point(1, y), c, Vector2.zero);
                if (i > 0) { vh.AddTriangle(v - 2, v - 1, v); vh.AddTriangle(v - 1, v + 1, v); }
            }
            if (orbit.a == 0) return;
            for (int ring = 0; ring < 2; ring++)
            {
                Vector2 prior = default;
                for (int i = 0; i <= 64; i++)
                {
                    float t = i * Mathf.PI * 2 / 64;
                    Vector2 p = Point(.5f + Mathf.Cos(t) * (.60f + ring * .10f) + Mathf.Sin(t) * .12f,
                        .65f + Mathf.Sin(t) * (.095f + ring * .024f) - Mathf.Cos(t) * .048f);
                    if (i > 0)
                    {
                        Vector2 n = new Vector2(prior.y - p.y, p.x - prior.x).normalized * .55f;
                        int v = vh.currentVertCount;
                        vh.AddVert(prior + n, orbit, Vector2.zero); vh.AddVert(prior - n, orbit, Vector2.zero);
                        vh.AddVert(p - n, orbit, Vector2.zero); vh.AddVert(p + n, orbit, Vector2.zero);
                        vh.AddTriangle(v, v + 1, v + 2); vh.AddTriangle(v, v + 2, v + 3);
                    }
                    prior = p;
                }
            }
        }
    }
}
