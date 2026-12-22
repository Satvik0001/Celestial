using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace Celestial.Tests
{
    public sealed class AtlasTests
    {
        [Test]
        public void AllChartsHaveDistinctNamesValidCoordinatesAndCompleteLines()
        {
            var codes=new HashSet<string>();
            var names=new HashSet<string>();
            var glyphs=new HashSet<int>();
            int plotted=0;
            for(int i=0;i<StarAtlas.Count;i++)
            {
                var c=StarAtlas.Get(i);
                Assert.IsTrue(codes.Add(c.code));
                Assert.IsTrue(names.Add(c.title));
                Assert.AreEqual(3,c.code.Length);
                Assert.Greater(c.stars[c.focus].hip,0);
                Assert.IsNotEmpty(c.label);
                Assert.Greater(c.edges.Length,0);
                Assert.AreEqual(0,c.edges.Length%2);
                foreach(int point in c.edges) Assert.That(point,Is.InRange(0,c.stars.Length-1));
                for(int j=0;j<c.stars.Length;j++)
                {
                    Assert.That(c.stars[j].ra,Is.InRange(0f,360f));
                    Assert.That(c.stars[j].dec,Is.InRange(-90f,90f));
                    Assert.IsTrue(float.IsFinite(c.points[j].sqrMagnitude));
                    Assert.LessOrEqual(Mathf.Abs(c.points[j].x),c.size.x*.5f+.00001f);
                    Assert.LessOrEqual(Mathf.Abs(c.points[j].y),c.size.y*.5f+.00001f);
                }
                plotted+=c.stars.Length;
                if (StarAtlas.Sign(i)>=0) Assert.IsTrue(glyphs.Add(StarAtlas.Sign(i)));
            }
            Assert.AreEqual(88,codes.Count);
            Assert.AreEqual(12,glyphs.Count);
            Assert.AreEqual(767,plotted);
            Assert.AreEqual("Vega",StarAtlas.Get(0).label);
            Assert.AreEqual(91262,StarAtlas.Get(0).stars[StarAtlas.Get(0).focus].hip);
            Assert.AreEqual("Orion",StarChart.Title(18));
            Assert.AreEqual("Lyra",StarChart.Title(88));
            Assert.IsNotNull(Resources.Load<TextAsset>("AtlasLicense"));
        }

        [Test]
        public void EveryThemeHasItsOwnLandscapeAndSurfaceWithinTheSheets()
        {
            var scenes=new HashSet<(Texture2D,Rect)>();
            var globes=new HashSet<(Texture2D,Vector2)>();
            foreach(var theme in Resources.Load<SkyBook>("SkyBook").themes)
            {
                var scene=theme.Landscape;
                var globe=theme.PlanetMap;
                Assert.IsNotNull(scene,theme.title);
                Assert.IsNotNull(globe,theme.title);
                Assert.GreaterOrEqual(scene.width,1500,theme.title);
                Assert.GreaterOrEqual(globe.height,1700,theme.title);
                Assert.IsTrue(scenes.Add((scene,theme.LandscapeRect)),theme.title);
                Assert.IsTrue(globes.Add((globe,theme.PlanetBand)),theme.title);
                Assert.Greater(theme.LandscapeRect.xMin,0);
                Assert.Less(theme.LandscapeRect.xMax,1);
                Assert.Greater(theme.PlanetBand.x,0);
                Assert.Less(theme.PlanetBand.x+theme.PlanetBand.y,1);
            }
            Assert.AreEqual(12,globes.Count);
        }
    }
}
