using System;
using System.Collections.Generic;
using UnityEngine;

namespace Celestial
{
    [Serializable]
    public sealed class SkyTheme
    {
        public string title;
        [Range(0,11)] public int artId;
        [Range(-35,35)] public float tilt;
        [Range(0,1)] public float ringOpacity, initialTurn;
        public Texture2D Landscape => Resources.Load<Texture2D>("Sky/Horizons"+(artId/3));
        public Texture2D PlanetMap => Resources.Load<Texture2D>("Sky/Worlds"+(artId/4));
        // Keep filtering and the drift animation clear of adjacent paintings.
        public Rect LandscapeRect => new Rect((artId%3+.012f)/3f,.002f,.976f/3f,.996f);
        public Vector2 PlanetBand => new Vector2((3-artId%4+.016f)*.25f,.968f*.25f);
        public Color zenith, horizon, accent, ink;
        public Color[] arrows;
        public Color clouds, bands, rings;
        [Range(0,1)] public float recolour;
        [Range(0, 2)] public float starIntensity = 1, particleIntensity = 1, animationSpeed = 1;
    }

    [CreateAssetMenu(menuName = "Celestial/Sky book")]
    public sealed class SkyBook : ScriptableObject
    {
        // Save IDs 0–5 keep their original meaning. IDs 9–11 are always available.
        public const int Chapters=9, ThemeCount=12;
        public static int UnlockAt(int id) => id>=Chapters ? 0 : id*5;
        public SkyTheme[] themes;
        public int campaignSeed = 24031;
        [Tooltip("Leave empty for the standard progression. Each custom band starts at firstLevel.")]
        public List<ProgressionBand> progression = new List<ProgressionBand>();
    }
}
