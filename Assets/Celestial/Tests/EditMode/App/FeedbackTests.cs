using NUnit.Framework;
using UnityEngine;

namespace Celestial.Tests
{
    public sealed class FeedbackTests
    {
        [Test]
        public void EveryCueAndLoopHasAnImportedClip()
        {
            foreach (Signal signal in System.Enum.GetValues(typeof(Signal)))
                CheckClip(signal.ToString());
            CheckClip("Drift");
            CheckClip("Halo");
        }

        [Test]
        public void OneActionGetsOnePatternEvenWhenMultipleCuesArrive()
        {
            var queue=new TouchQueue();
            var settings=new HapticSettings();
            queue.Request(TouchCue.Tap);
            queue.Request(TouchCue.Hint);
            Assert.IsTrue(queue.Take(0,settings,out var hint));
            Assert.AreEqual(settings.Pattern(TouchCue.Hint),hint);
            Assert.Greater(hint.Second,hint.First);
            Assert.IsFalse(queue.Take(.2,settings,out _));

            queue.Request(TouchCue.Move);
            queue.Request(TouchCue.Blocked);
            queue.Request(TouchCue.Tap);
            Assert.IsTrue(queue.Take(.25,settings,out var blocked));
            Assert.AreEqual(settings.Pattern(TouchCue.Blocked),blocked);
            Assert.Greater(blocked.First,blocked.Second);
            queue.Request(TouchCue.Move);
            Assert.IsFalse(queue.Take(.27,settings,out _));
            Assert.IsFalse(queue.Take(.5,settings,out _),"A discarded tap must never play later.");
        }

        [Test]
        public void RewardsHaveDistinctRhythmsAndCancelCleanly()
        {
            var settings=new HapticSettings();
            var queue=new TouchQueue();
            queue.Request(TouchCue.Complete);
            Assert.IsTrue(queue.Take(0,settings,out var win));
            Assert.AreEqual(2,win.Count);
            queue.Request(TouchCue.Unlock);
            Assert.IsTrue(queue.Take(.65,settings,out var unlock));
            Assert.AreEqual(3,unlock.Count);
            Assert.Greater(unlock.Third,unlock.Second);
            Assert.Greater(unlock.Second,unlock.First);
            queue.Request(TouchCue.Tap);
            queue.Clear();
            Assert.IsFalse(queue.Take(1,settings,out _));
            settings.rewards=0;
            queue.Request(TouchCue.Unlock);
            Assert.IsFalse(queue.Take(2,settings,out _));
        }

        [Test]
        public void PatternLevelsAreBoundedAndRoutineGesturesStayShort()
        {
            var settings=new HapticSettings();
            foreach (TouchCue cue in System.Enum.GetValues(typeof(TouchCue)))
            {
                var p=settings.Pattern(cue);
                Assert.That(p.Duration,Is.InRange(10,30));
                Assert.That(p.First,Is.InRange(1,210));
                Assert.That(p.Length,Is.LessThan(260));
                if (p.Count>1) Assert.Greater(p.Spacing,p.Duration);
            }
            Assert.Less(settings.Pattern(TouchCue.Tap).First,settings.Pattern(TouchCue.Move).First);
            Assert.AreEqual(1,settings.Pattern(TouchCue.Move).Count);
            Assert.AreEqual(1,settings.Pattern(TouchCue.Restart).Count);
            Assert.Less(settings.Pattern(TouchCue.Undo).Second,settings.Pattern(TouchCue.Undo).First);
        }

        static void CheckClip(string name)
        {
            var clip = Resources.Load<AudioClip>("Audio/" + name);
            Assert.IsNotNull(clip, name);
            Assert.Greater(clip.samples, 0, name);
            Assert.AreEqual(1, clip.channels, name);
        }

        [Test]
        public void EffectsAndHapticsRespectMasterAndBedtimePreferences()
        {
            var host = new GameObject("Feedback preferences test");
            try
            {
                var feedback = host.AddComponent<Feedback>();
                feedback.Initialize();
                var prefs = new Preferences { master = .5f, effects = .8f, music = 0, ambience = 0 };
                feedback.Apply(prefs);
                var sources = host.GetComponents<AudioSource>();
                Assert.AreEqual(5, sources.Length);
                foreach (var source in sources)
                    Assert.AreEqual(source.loop ? 0 : .232f, source.volume, .001f);
                Assert.IsTrue(feedback.AllowsImpact(Signal.Selection));
                Assert.IsFalse(feedback.AllowsImpact(Signal.Release));
                Assert.IsFalse(feedback.AllowsImpact(Signal.Transform));
                prefs.sound = false;
                prefs.haptics = false;
                feedback.Apply(prefs);
                foreach (var source in sources) Assert.AreEqual(0f, source.volume);
                Assert.IsFalse(feedback.AllowsImpact(Signal.Button));
                Assert.IsTrue(feedback.AllowsImpact(Signal.Complete));
                prefs.bedtime = true;
                prefs.quietBedtime = true;
                feedback.Apply(prefs);
                Assert.IsFalse(feedback.AllowsImpact(Signal.Complete));
                prefs.quietBedtime = false;
                prefs.haptics = true;
                feedback.Apply(prefs);
                Assert.IsTrue(feedback.AllowsImpact(Signal.Blocked));
                prefs.vibration = false;
                feedback.Apply(prefs);
                Assert.IsFalse(feedback.AllowsImpact(Signal.Unlock));
            }
            finally { Object.DestroyImmediate(host); }
        }
    }
}
