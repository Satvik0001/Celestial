using UnityEngine;
using UnityEngine.UI;

namespace Celestial
{
    /// <summary>Layered original sky art with subtle, scalable ambient motion.</summary>
    public sealed class SkyBackdrop : MonoBehaviour
    {
        [SerializeField] private RawImage sky;
        private Material tones;
        private Rect landscape;
        [SerializeField] private SkyGradient gradient;
        [SerializeField] private RawImage[] clouds = new RawImage[2];
        private const int StarCount = 44;
        [SerializeField] private RawImage[] stars = new RawImage[StarCount];
        private readonly Vector2[] starPositions = new Vector2[StarCount];
        private static readonly Vector2[] handPlaced =
        {
            new(.12f,.91f),new(.77f,.94f),new(.42f,.82f),new(.21f,.71f),new(.88f,.67f),
            new(.09f,.49f),new(.68f,.59f),new(.92f,.37f),new(.34f,.32f),new(.79f,.23f)
        };
        private Texture2D cloudTexture;
        private Color starlight;
        private float clock, motion, speed, intensity;
        private bool home;

        public void Apply(SkyTheme theme, Preferences prefs, bool home)
        {
            if (sky == null) Build();
            if (!tones && sky.material && sky.material.shader==Resources.Load<Shader>("SkyTone"))
                sky.material=tones=new Material(sky.material);
            this.home = home;
            landscape=theme.LandscapeRect;
            sky.texture=theme.Landscape;
            if (tones)
            {
                tones.SetColor("_Zenith",theme.zenith);
                tones.SetColor("_Horizon",theme.horizon);
                tones.SetColor("_Glow",theme.accent);
                tones.SetFloat("_Strength",theme.recolour*.12f);
            }
            motion = prefs.Motion;
            speed = Mathf.Max(0, theme.animationSpeed) * (prefs.bedtime ? .6f : 1);
            intensity = theme.starIntensity * (prefs.bedtime ? .48f : 1f);
            float brightness = Mathf.Clamp01(prefs.brightness) * (prefs.bedtime ? .48f : 1);
            Color tint = Color.Lerp(Color.white, theme.accent, .12f);
            sky.color = tint * Mathf.Lerp(.48f, 1f, brightness);
            sky.color = new Color(sky.color.r, sky.color.g, sky.color.b, 1);
            gradient.Apply(theme.zenith, theme.horizon, theme.accent, home, brightness);
            starlight = Color.Lerp(theme.accent, Color.white, .5f);
            clouds[0].color = new Color(theme.accent.r, theme.accent.g, theme.accent.b, (home ? .085f : 0f) * brightness);
            clouds[1].color = new Color(theme.horizon.r, theme.horizon.g, theme.horizon.b, (home ? .11f : 0f) * brightness);
            Refresh();
        }

        private void Build()
        {
            sky = Image("Painted night", null);
            var shader=Resources.Load<Shader>("SkyTone");
            if (shader && shader.isSupported) sky.material=tones=new Material(shader);
            Fill(sky.rectTransform);
            var gradientObject = new GameObject("Atmosphere", typeof(RectTransform), typeof(CanvasRenderer), typeof(SkyGradient));
            gradientObject.transform.SetParent(transform, false);
            gradient = gradientObject.GetComponent<SkyGradient>();
            gradient.raycastTarget = false;
            Fill(gradient.rectTransform);
            cloudTexture = MakeCloud();
            for (int i = 0; i < clouds.Length; i++)
            {
                clouds[i] = Image("Nebula drift", cloudTexture);
                var rt = clouds[i].rectTransform;
                rt.anchorMin = new Vector2(-.5f, .30f + i * .15f);
                rt.anchorMax = new Vector2(1.2f, .82f + i * .15f);
                rt.offsetMin = rt.offsetMax = Vector2.zero;
            }
            Texture2D star = Resources.Load<Texture2D>("Sky/Star");
            for (int i = 0; i < stars.Length; i++)
            {
                // Hand-placed stars first, then an evenly scattered low-discrepancy fill so the middle isn't empty.
                starPositions[i] = i < handPlaced.Length
                    ? handPlaced[i]
                    : new Vector2(.04f + .92f * Frac(i * .7548776662f + .21f), .03f + .94f * Frac(i * .5698402909f + .47f));
                stars[i] = Image("Distant starlight", star);
                var rt = stars[i].rectTransform;
                rt.anchorMin = rt.anchorMax = starPositions[i];
                rt.sizeDelta = i < handPlaced.Length ? Vector2.one * (14 + (i % 3) * 5) : Vector2.one * (8 + (i % 4) * 3);
            }
        }

        private static float Frac(float v) => v - Mathf.Floor(v);

        private RawImage Image(string title, Texture texture)
        {
            var child = new GameObject(title, typeof(RectTransform), typeof(CanvasRenderer), typeof(RawImage));
            child.transform.SetParent(transform, false);
            var image = child.GetComponent<RawImage>();
            image.texture = texture;
            image.raycastTarget = false;
            return image;
        }

        private static void Fill(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
            rt.offsetMin = rt.offsetMax = Vector2.zero;
        }

        private static Texture2D MakeCloud()
        {
            const int size = 96;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float u = x / (size - 1f), v = y / (size - 1f);
                    float dx = (u - .5f) * 2, dy = (v - .5f) * 2;
                    float envelope = Mathf.Clamp01(1 - dx * dx - dy * dy);
                    float noise = Mathf.PerlinNoise(u * 4.2f + 3, v * 5.4f + 6);
                    float alpha = envelope * envelope * (.35f + .65f * noise);
                    pixels[y * size + x] = new Color(1, 1, 1, alpha);
                }
            tex.SetPixels32(pixels);
            tex.Apply(false, true);
            return tex;
        }

        private void Update()
        {
            if (sky == null || motion <= 0) return;
            clock += Time.unscaledDeltaTime * speed;
            Refresh();
        }

        private void OnRectTransformDimensionsChange()
        {
            if (Application.isPlaying && sky != null && landscape.width>0) Refresh();
        }

        private void Refresh()
        {
            if (sky.texture != null && transform is RectTransform rt && rt.rect.height > 0)
            {
                float viewAspect = rt.rect.width / rt.rect.height;
                float artAspect = sky.texture.width*landscape.width/(sky.texture.height*landscape.height);
                float w = Mathf.Min(1, viewAspect / artAspect) * .98f;
                float h = Mathf.Min(1, artAspect / viewAspect) * .98f;
                float dx = Mathf.Sin(clock * .09f) * .007f * motion;
                float dy = Mathf.Cos(clock * .07f) * .006f * motion;
                // Anchor the horizon near the bottom on shorter screens.
                sky.uvRect = new Rect(landscape.x+landscape.width*((1-w)*.5f+dx),
                    landscape.y+landscape.height*((1-h)*.10f+.006f+dy),
                    w*landscape.width,h*landscape.height);
            }
            for (int i = 0; i < clouds.Length; i++)
            {
                clouds[i].rectTransform.anchoredPosition =
                    new Vector2(Mathf.Sin(clock * .13f + i * 2) * 40, Mathf.Cos(clock * .11f + i) * 18) * motion;
            }
            for (int i = 0; i < stars.Length; i++)
            {
                float pulse = Mathf.Pow((Mathf.Sin(clock * (.65f + i * .018f) + i * 4.1f) + 1) * .5f, 8);
                float alpha = (.10f + .42f * pulse * motion) * intensity * (home ? 1 : .6f);
                if (!stars[i]) continue;
                stars[i].color = new Color(starlight.r, starlight.g, starlight.b, Mathf.Clamp01(alpha));
            }
        }

        private void OnDestroy()
        {
            if (!Application.isPlaying) return;
            if (cloudTexture != null) Destroy(cloudTexture);
            if (tones) Destroy(tones);
        }
    }
}
