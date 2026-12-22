using System;
using UnityEngine;

namespace Celestial
{
    // J2000 coordinates in degrees. 99 means the star is missing from the magnitude-limited subset.
    [Serializable]
    public struct AtlasStar
    {
        public float ra,dec,mag;
        public int hip;
    }

    [Serializable]
    public sealed class Constellation
    {
        public string code,title,label;
        public int focus;
        public AtlasStar[] stars;
        public int[] edges;
        [NonSerialized] public Vector2[] points;
        [NonSerialized] public Vector2 size;

        // Stereographic projection about the mean direction. The unit-vector
        // centre handles both the RA seam and high-declination figures.
        public void Project()
        {
            points=new Vector2[stars.Length];
            Vector3 Direction(AtlasStar s)
            {
                float ra=s.ra*Mathf.Deg2Rad,dec=s.dec*Mathf.Deg2Rad;
                return new Vector3(Mathf.Cos(dec)*Mathf.Cos(ra), Mathf.Cos(dec)*Mathf.Sin(ra), Mathf.Sin(dec));
            }
            Vector3 centre=Vector3.zero;
            foreach(var star in stars) centre+=Direction(star);
            centre.Normalize();
            var east=Vector3.Cross(Vector3.forward,centre).normalized;
            var north=Vector3.Cross(centre,east);
            Vector2 lo=Vector2.positiveInfinity,hi=Vector2.negativeInfinity;
            for(int i=0;i<stars.Length;i++)
            {
                var d=Direction(stars[i]);
                points[i]=new Vector2(-Vector3.Dot(d,east),Vector3.Dot(d,north))*(2/(1+Vector3.Dot(d,centre)));
                lo=Vector2.Min(lo,points[i]);
                hi=Vector2.Max(hi,points[i]);
            }
            size=hi-lo;
            for(int i=0;i<points.Length;i++) points[i]-=(lo+hi)*.5f;
        }
    }

    public static class StarAtlas
    {
        [Serializable] sealed class Catalogue { public Constellation[] charts=Array.Empty<Constellation>(); }
        static Constellation[] charts;
        public const int Count=88;
        public static Constellation Get(int index)
        {
            if (charts==null)
            {
                var file=Resources.Load<TextAsset>("Atlas");
                charts=JsonUtility.FromJson<Catalogue>(file.text).charts;
                if (charts.Length!=Count) throw new InvalidOperationException("Incomplete atlas.");
                foreach(var figure in charts) figure.Project();
            }
            return charts[(index%Count+Count)%Count];
        }

        // Traditional sign glyphs accompany twelve figures. The two sets have different boundaries.
        public static int Sign(int index) => index>=6 && index<18 ? index-6 : -1;
    }
}
