#if UNITY_EDITOR
using System;
using System.Collections;
using System.IO;
using System.Reflection;
using NUnit.Framework;
using Unity.Profiling;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace Celestial.Tests
{
    // Exercises the real canvas at phone aspect ratios without changing the desktop resolution.
    public sealed class PortraitTests
    {
        CelestialApp game;
        Camera lens;
        RenderTexture target;
        string folder;
        readonly MethodInfo layout = typeof(CelestialApp).GetMethod("Layout",BindingFlags.NonPublic|BindingFlags.Instance);

        [UnitySetUp]
        public IEnumerator Create()
        {
            folder=Path.Combine(Application.temporaryCachePath,"SkyPreview-"+Guid.NewGuid().ToString("N"));
            lens=new GameObject("Portrait camera",typeof(Camera),typeof(AudioListener)).GetComponent<Camera>();
            game=lens.gameObject.AddComponent<CelestialApp>();
            game.profileDirectory=folder;
            yield return null;
            game.enabled=false;
            game.Prefs.sound=false;
            game.Prefs.reducedMotion=true;
            game.ApplyPreferences();
        }

        [UnityTearDown]
        public IEnumerator Dispose()
        {
            FreeTarget();
            Object.Destroy(lens.gameObject);
            yield return null;
            if (Directory.Exists(folder))
            {
                File.Delete(Path.Combine(folder,"sky-0.json"));
                File.Delete(Path.Combine(folder,"sky-1.json"));
                Directory.Delete(folder);
            }
        }

        void FreeTarget()
        {
            if (!target) return;
            lens.targetTexture=null;
            target.Release();
            Object.Destroy(target);
        }

        void Resize(int width, int height, int top, int bottom)
        {
            FreeTarget();
            var canvas=game.Board.GetComponentInParent<Canvas>(true);
            if (SystemInfo.graphicsDeviceType!=GraphicsDeviceType.Null)
            {
                target=new RenderTexture(width,height,24,RenderTextureFormat.ARGB32);
                lens.targetTexture=target;
                canvas.renderMode=RenderMode.ScreenSpaceCamera;
                canvas.worldCamera=lens;
                canvas.planeDistance=2;
            }
            var safe=new Rect(0,bottom,width,height-top-bottom);
            layout.Invoke(game,new object[]{safe});
            game.Draw(false);
            Canvas.ForceUpdateCanvases();
            foreach(var button in canvas.GetComponentsInChildren<SoftButton>())
            {
                var rect=(RectTransform)button.transform;
                var p=rect.anchoredPosition;
                Assert.IsTrue(float.IsFinite(p.x) && float.IsFinite(p.y));
                if (!target) continue;
                Vector3[] corners=new Vector3[4];
                // Scrolling cards intentionally extend past the screen. Check the
                // viewport that clips them and each card's actual horizontal extent.
                var clip=rect.GetComponentInParent<UnityEngine.UI.RectMask2D>();
                if(clip)
                {
                    rect.GetWorldCorners(corners);
                    foreach(var point in corners)
                        Assert.That(lens.WorldToScreenPoint(point).x,Is.InRange(-1f,width+1f),button.name);
                    rect=clip.rectTransform;
                }
                rect.GetWorldCorners(corners);
                foreach(var point in corners)
                {
                    Vector2 pixel=lens.WorldToScreenPoint(point);
                    Assert.That(pixel.x,Is.InRange(-1f,width+1f),button.name);
                    Assert.That(pixel.y,Is.InRange(bottom-1f,height-top+1f),button.name);
                }
            }
        }

        void VerifyPixels(string name)
        {
            if (!target) return;
            lens.Render();
            var previous=RenderTexture.active;
            var image=new Texture2D(target.width,target.height,TextureFormat.RGB24,false);
            try
            {
                RenderTexture.active=target;
                image.ReadPixels(new Rect(0,0,target.width,target.height),0,0);
                image.Apply();
                int bright=0;
                foreach(var pixel in image.GetPixels32()) if (pixel.r>155 && pixel.b>170) bright++;
                Assert.Greater(bright,300,name);
                if (Array.IndexOf(Environment.GetCommandLineArgs(),"-celestialPreviews")>=0)
                {
                    Directory.CreateDirectory("Proof");
                    File.WriteAllBytes(Path.Combine("Proof",name+".png"),image.EncodeToPNG());
                }
            }
            finally { RenderTexture.active=previous; Object.Destroy(image); }
        }

        [UnityTest]
        public IEnumerator ShortTallAndInsetPhones()
        {
            Resize(390,682,0,0);
            VerifyPixels("Short");
            Resize(468,990,0,0);
            VerifyPixels("Home");
            game.Go(Page.Collection);
            Resize(468,990,0,0);
            VerifyPixels("Atlas");
            var skyCanvas=game.Board.GetComponentInParent<Canvas>(true);
            void Tap(string title) => Array.Find(skyCanvas.GetComponentsInChildren<SoftButton>(),b=>b.name==title).onClick.Invoke();
            Tap("Lyra");
            Resize(390,652,0,0);
            VerifyPixels("Lyra");
            game.Back();
            Tap("Zodiac");
            Resize(468,990,0,0);
            VerifyPixels("Zodiac");
            Tap("Taurus");
            Resize(468,990,0,0);
            VerifyPixels("Taurus");
            Tap("Help");
            Resize(390,682,0,0);
            VerifyPixels("Guide");
            game.Home();
            Resize(468,990,0,0);
            var root=game.Board.GetComponentInParent<Canvas>(true);
            var globe=root.GetComponentInChildren<PlanetView>();
            Assert.IsNotNull(globe);
            if (target)
            {
                var mat=globe.GetComponent<UnityEngine.UI.RawImage>().material;
                Assert.AreEqual("Celestial/Planet",mat.shader.name);
                Assert.IsTrue(mat.shader.isSupported);
                var pointer=new UnityEngine.EventSystems.PointerEventData(UnityEngine.EventSystems.EventSystem.current){scrollDelta=Vector2.up*3};
                globe.OnScroll(pointer);
                VerifyPixels("Turned");
            }
            game.Go(Page.Themes);
            Resize(390,652,0,0);
            VerifyPixels("ThemesCompact");
            Resize(468,990,0,0);
            VerifyPixels("Themes");
            Array.Find(root.GetComponentsInChildren<SoftButton>(),b=>b.name=="Sea Glass").onClick.Invoke();
            Resize(468,990,0,0);
            VerifyPixels("SeaGlass");
            for(int k=0;k<SkyBook.ThemeCount;k++)
            {
                if (Array.IndexOf(Environment.GetCommandLineArgs(),"-celestialPreviews")>=0)
                    VerifyPixels("Theme"+k);
                Tap("Next theme");
                Canvas.ForceUpdateCanvases();
            }
            game.Back();
            game.Home();
            game.Begin(Journey.Campaign,1);
            game.Begin(Journey.Campaign,1);
            for(int i=0;i<200 && game.Current!=Page.Play;i++) yield return null;
            Assert.AreEqual(Page.Play,game.Current);
            Resize(468,990,0,0);
            VerifyPixels("Tutorial");
            game.Home();
            game.Begin(Journey.Replay,83);
            for(int i=0;i<200 && game.Current!=Page.Play;i++) yield return null;
            Assert.AreEqual(Page.Play,game.Current);
            Resize(468,990,0,0);
            VerifyPixels("Advanced");
            Resize(360,800,44,32);
            VerifyPixels("Insets");
            game.Go(Page.Settings);
            Resize(320,568,25,16);
            VerifyPixels("SettingsCompact");

            // These counters include the editor and the test runner. They are diagnostics only.
            using var batches=ProfilerRecorder.StartNew(ProfilerCategory.Render,"Batches Count",32);
            using var gc=ProfilerRecorder.StartNew(ProfilerCategory.Memory,"GC Allocated In Frame",32);
            for(int i=0;i<32;i++) yield return null;
            if (batches.Valid && gc.Valid && batches.Count>0 && gc.Count>0)
                Debug.Log($"Editor diagnostic, compact settings frame. Batches {batches.LastValue}, GC bytes {gc.LastValue}.");
        }
    }
}
#endif
