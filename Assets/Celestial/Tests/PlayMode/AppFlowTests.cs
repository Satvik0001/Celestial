using System;
using System.Collections;
using System.IO;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.EventSystems;
using System.Collections.Generic;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace Celestial.Tests
{
    public sealed class AppFlowTests
    {
        CelestialApp app;
        string folder;

        [UnitySetUp]
        public IEnumerator Create()
        {
            folder=Path.Combine(Application.temporaryCachePath,"Celestial-"+Guid.NewGuid().ToString("N"));
            app=new GameObject("Test player",typeof(AudioListener)).AddComponent<CelestialApp>();
            app.profileDirectory=folder;
            yield return null;
            yield return null;
            Assert.AreEqual(Page.Home,app.Current);
            app.Prefs.sound=false;
            app.Prefs.reducedMotion=true;
            app.ChangeSettings(true);
        }

        [UnityTearDown]
        public IEnumerator Close()
        {
            if (app) Object.Destroy(app.gameObject);
            yield return null;
            if (Directory.Exists(folder))
            {
                File.Delete(Path.Combine(folder,"sky-0.json"));
                File.Delete(Path.Combine(folder,"sky-1.json"));
                Directory.Delete(folder);
            }
        }

        void Tap(string name)
        {
            var root=app.Board.GetComponentInParent<Canvas>(true);
            var button=Array.Find(root.GetComponentsInChildren<Button>(),b=>b.name==name);
            Assert.IsNotNull(button,"Missing button "+name);
            Assert.IsTrue(button.interactable);
            button.onClick.Invoke();
        }

        IEnumerator Wait(Page expected)
        {
            float limit=Time.realtimeSinceStartup+8;
            while (app.Current!=expected && Time.realtimeSinceStartup<limit) yield return null;
            Assert.AreEqual(expected,app.Current);
        }

        IEnumerator StartLevel()
        {
            Tap("Play");
            Assert.AreEqual(Page.Welcome,app.Current);
            Tap("Start level 1");
            yield return Wait(Page.Play);
            Assert.AreEqual(3,app.Session.Board.RemainingCount);
        }

        [UnityTest]
        public IEnumerator PlanetFollowsDragAndRespectsReducedMotion()
        {
            if (SystemInfo.graphicsDeviceType==UnityEngine.Rendering.GraphicsDeviceType.Null) Assert.Ignore("Requires a graphics device");
            var canvas=app.Board.GetComponentInParent<Canvas>(true);
            PlanetView Find() => canvas.GetComponentInChildren<PlanetView>();
            var globe=Find();
            var rect=(RectTransform)globe.transform;
            Canvas.ForceUpdateCanvases();
            var p=new PointerEventData(EventSystem.current) {pointerId=2, position=RectTransformUtility.WorldToScreenPoint(null,rect.position)};
            var hits=new List<RaycastResult>();
            EventSystem.current.RaycastAll(p,hits);
            Assert.AreEqual(globe.gameObject,hits[0].gameObject);
            var initial=globe.Turns;
            ExecuteEvents.Execute(globe.gameObject,p,ExecuteEvents.pointerDownHandler);
            p.position+=Vector2.right*rect.rect.width*canvas.scaleFactor*.2f;
            ExecuteEvents.Execute(globe.gameObject,p,ExecuteEvents.dragHandler);
            Assert.Greater(globe.Turns,initial);
            var moved=globe.Turns;
            globe.OnDrag(new PointerEventData(EventSystem.current){pointerId=3});
            Assert.AreEqual(moved,globe.Turns);
            ExecuteEvents.Execute(globe.gameObject,p,ExecuteEvents.pointerUpHandler);
            yield return null;
            Assert.AreEqual(moved,globe.Turns);
            app.Prefs.reducedMotion=false;
            app.ChangeSettings(true);
            globe=Find();
            initial=globe.Turns;
            yield return null;
            yield return null;
            Assert.Greater(globe.Turns,initial);
            globe.OnPointerDown(p);
            p.position+=Vector2.up*50;
            globe.OnDrag(p);
            globe.OnPointerUp(p);
            moved=globe.Turns;
            yield return null;
            Assert.Greater(globe.Turns,moved);
            Assert.AreEqual(Quaternion.identity,globe.transform.localRotation);
        }

        [UnityTest]
        public IEnumerator ThemePreviewDoesNotSpendOrOverrideUntilApplied()
        {
            int balance=app.Profile.stardust;
            Tap("Themes");
            Tap("Emberfall");
            Assert.AreEqual(Page.ThemePreview,app.Current);
            Assert.IsFalse(app.Profile.HasTheme(6));
            Assert.AreEqual(-1,app.Prefs.theme);
            Tap("Back");
            Tap("Sea Glass");
            Tap("Use this theme");
            Assert.AreEqual(11,app.Profile.Theme);
            Tap("Back");
            Assert.AreEqual(Page.Home,app.Current);
            app.Suspend();
            Assert.AreEqual(11,new ProfileStore(folder).Load().Theme);
            Tap("Themes");
            Tap("Follow campaign chapters");
            Assert.AreEqual(0,app.Profile.Theme);
            Assert.AreEqual(balance,app.Profile.stardust);
            yield return null;
        }

        [UnityTest]
        public IEnumerator AtlasScrollReusesCardsAndKeepsTheSelectedFigure()
        {
            Tap("Star atlas");
            yield return null;
            var canvas=app.Board.GetComponentInParent<Canvas>(true);
            var scroll=canvas.GetComponentInChildren<ScrollRect>();
            Assert.Less(canvas.GetComponentsInChildren<StarChart>().Length,20);
            scroll.verticalNormalizedPosition=0;
            yield return null;
            yield return null;
            Tap("Vulpecula");
            Assert.AreEqual(Page.StarDetail,app.Current);
            Tap("Back");
            Tap("A–Z");
            Tap("Andromeda");
            Tap("Next");
            Assert.IsTrue(Array.Exists(canvas.GetComponentsInChildren<Text>(),t=>t.text=="Antlia"));
            Tap("Back");
            Tap("Zodiac");
            Tap("Aries");
            Tap("Next");
            Assert.IsTrue(Array.Exists(canvas.GetComponentsInChildren<Text>(),t=>t.text=="Taurus"));
            Tap("Help");
            Assert.AreEqual(Page.Sources,app.Current);
            Tap("Back");
            Tap("Back");
            Tap("Back");
            Assert.AreEqual(Page.Home,app.Current);
        }

        [UnityTest]
        public IEnumerator ProceduralIconsAndAtlasHaveRenderers()
        {
            var canvas=app.Board.GetComponentInParent<Canvas>(true);
            var icons=canvas.GetComponentsInChildren<Glyph>();
            Assert.GreaterOrEqual(icons.Length,8);
            foreach(var glyph in icons)
                Assert.IsNotNull(glyph.GetComponent<CanvasRenderer>(),glyph.name);
            Tap("Star atlas");
            yield return null;
            var chart=canvas.GetComponentInChildren<StarChart>();
            Assert.IsNotNull(chart.GetComponent<CanvasRenderer>());
            Assert.IsFalse(chart.raycastTarget);
        }

        [UnityTest]
        public IEnumerator PointerRaycastTargetsPuzzleAndModalSeparately()
        {
            yield return StartLevel();
            Canvas.ForceUpdateCanvases();
            var head=app.Session.Board.Level.arrows[1].Head;
            var screen=RectTransformUtility.WorldToScreenPoint(null,app.Board.transform.TransformPoint(app.Board.CellToLocal(head)));
            var pointer=new PointerEventData(EventSystem.current){position=screen,button=PointerEventData.InputButton.Left};
            var hits=new List<RaycastResult>();
            EventSystem.current.RaycastAll(pointer,hits);
            Assert.IsNotEmpty(hits);
            Assert.AreEqual(app.Board.gameObject,hits[0].gameObject);
            ExecuteEvents.Execute(hits[0].gameObject,pointer,ExecuteEvents.pointerClickHandler);
            Assert.AreEqual(1,app.Session.Board.Turn);
            app.Go(Page.Pause);
            Canvas.ForceUpdateCanvases();
            EventSystem.current.RaycastAll(pointer,hits);
            Assert.IsFalse(hits.Exists(h=>h.gameObject==app.Board.gameObject));
            yield return null;
        }

        [UnityTest]
        public IEnumerator ChaptersUnlockAndKeepCustomTheme()
        {
            app.Profile.introduced=true;
            app.Profile.next=5;
            app.Begin(Journey.Campaign,5);
            yield return Wait(Page.Play);
            foreach (int id in app.Session.Board.Level.solution)
            {
                app.TryRelease(id);
                yield return new WaitForSecondsRealtime(.29f);
            }
            yield return Wait(Page.Unlock);
            Assert.AreEqual(5,app.Profile.Stars);
            Tap("Use this theme");
            Assert.AreEqual(Page.Won,app.Current);
            Assert.AreEqual(1,app.Prefs.theme);
            Tap("Next level");
            yield return Wait(Page.Play);
            Assert.AreEqual(6,app.Session.Number);
        }

        [UnityTest]
        public IEnumerator RapidTapPauseResumeAndSaveDuringFlight()
        {
            yield return StartLevel();
            app.TryRelease(2);
            app.TryRelease(2);
            Assert.AreEqual(1,app.Session.Board.Turn);
            app.TryRelease(1);
            Assert.AreEqual(2,app.Session.Board.Turn);
            app.SendMessage("OnApplicationPause",true);
            Assert.AreEqual(Page.Pause,app.Current);
            yield return new WaitForSecondsRealtime(.3f);
            Assert.IsTrue(app.Board.IsAnimating);
            var resumed=new ProfileStore(folder).Load().campaign.Restore(1);
            Assert.AreEqual(2,resumed.Turn);
            app.SendMessage("OnApplicationPause",false);
            Tap("Resume");
            yield return new WaitForSecondsRealtime(.35f);
            Assert.IsFalse(app.Board.IsAnimating);
            Tap("Undo");
            Assert.AreEqual(1,app.Session.Board.Turn);
            Tap("Undo");
            Assert.AreEqual(0,app.Session.Board.Turn);
            Tap("Hint");
            Assert.AreEqual(1,app.Profile.hints);
            app.TryRelease(2);
            yield return new WaitForSecondsRealtime(.35f);
            Tap("Restart");
            Assert.AreEqual(Page.Restart,app.Current);
            Tap("Restart");
            Assert.AreEqual(0,app.Session.Board.Turn);
        }

        [UnityTest]
        public IEnumerator TutorialCompletesOnceAndAdvances()
        {
            yield return StartLevel();
            foreach (int id in app.Session.Board.Level.solution)
            {
                app.TryRelease(id);
                yield return new WaitForSecondsRealtime(.35f);
            }
            yield return Wait(Page.Won);
            Assert.AreEqual(2,app.Profile.next);
            Assert.AreEqual(1,new ProfileStore(folder).Load().solved);
            Tap("Next level");
            yield return Wait(Page.Play);
            Assert.AreEqual(2,app.Session.Number);
            Assert.AreEqual(0,app.Session.Board.Turn);
        }

        [UnityTest]
        public IEnumerator FinishDailyAndEndlessWithoutChangingCampaign()
        {
            foreach (Journey mode in new[] { Journey.Daily, Journey.Endless })
            {
                int index = mode==Journey.Daily ? app.Today : app.Profile.infinite;
                app.Begin(mode,index);
                yield return Wait(Page.Play);
                var run=app.Session;
                foreach(int id in run.Board.Level.solution)
                {
                    app.TryRelease(id);
                    yield return new WaitForSecondsRealtime(.31f);
                }
                if (mode==Journey.Endless)
                {
                    float until=Time.realtimeSinceStartup+8;
                    while ((app.Session==run || app.Current!=Page.Play) && Time.realtimeSinceStartup<until) yield return null;
                    Assert.AreEqual(Page.Play,app.Current);
                    Assert.AreEqual(Journey.Endless,app.Session.Mode);
                    Assert.AreEqual(index+1,app.Session.Number);
                    Assert.AreEqual(0,app.Session.Board.Turn);
                }
                else yield return Wait(Page.Won);
                Tap("Home");
                Assert.AreEqual(Page.Home,app.Current);
            }
            var saved = new ProfileStore(folder).Load();
            Assert.AreEqual(1,saved.next);
            Assert.AreEqual(2,saved.infinite);
            Assert.AreEqual(1,saved.dailyWins.Count);
            Assert.AreEqual(2,saved.solved);
        }

        [UnityTest]
        public IEnumerator NavigationAndIndependentDailyAndEndlessSessions()
        {
            Tap("Settings");
            foreach (string title in new[]{"Sound","Statistics","Themes","How to play","Privacy policy","Star atlas"})
            {
                Tap(title);
                yield return null;
                Assert.AreNotEqual(Page.Settings,app.Current);
                Tap("Back");
                Assert.AreEqual(Page.Settings,app.Current);
            }
            Tap("Back");
            Tap("Daily puzzle");
            yield return Wait(Page.Play);
            int seed=app.Session.Board.Level.seed;
            Assert.AreEqual(app.Today,seed);
            app.TryRelease(app.Session.Board.Hint());
            yield return new WaitForSecondsRealtime(.3f);
            Tap("Home");
            Tap("Return home");
            Tap("Endless");
            yield return Wait(Page.Play);
            Assert.AreEqual(Journey.Endless,app.Session.Mode);
            app.Home();
            Tap("Daily puzzle");
            yield return Wait(Page.Play);
            Assert.AreEqual(1,app.Session.Board.Turn);
            Assert.AreEqual(seed,app.Session.Board.Level.seed);
        }
    }
}
