using System;
using System.IO;
using NUnit.Framework;
using UnityEngine;

namespace Celestial.Tests
{
    public sealed class ProfileTests
    {
        string folder;
        ProfileStore store;

        [SetUp]
        public void SetUp()
        {
            folder = Path.Combine(Path.GetTempPath(), "CelestialTest-" + Guid.NewGuid().ToString("N"));
            store = new ProfileStore(folder);
        }

        [TearDown]
        public void CleanUp()
        {
            if (!Directory.Exists(folder)) return;
            foreach (string name in new[] { "sky-0.json", "sky-1.json" })
                File.Delete(Path.Combine(folder, name));
            Directory.Delete(folder);
        }

        [TestCase("{")]
        [TestCase("{}")]
        [TestCase("{\"serial\":2,\"payload\":\"{}\",\"checksum\":\"bad\"}")]
        public void BrokenLatestSaveFallsBackThenCanBeReplaced(string broken)
        {
            var data = new Observatory { next = 4 };
            Assert.IsTrue(store.Save(data));
            data.next = 5;
            Assert.IsTrue(store.Save(data));
            File.WriteAllText(Path.Combine(folder, "sky-0.json"), broken);
            var recovered = new ProfileStore(folder);
            var fallback = recovered.Load();
            Assert.AreEqual(4, fallback.next);
            fallback.next = 6;
            Assert.IsTrue(recovered.Save(fallback));
            Assert.AreEqual(6, new ProfileStore(folder).Load().next);
        }

        [Test]
        public void InvalidDataInBothSlotsCreatesUsableDefaults()
        {
            Directory.CreateDirectory(folder);
            File.WriteAllText(Path.Combine(folder, "sky-0.json"), "{}");
            File.WriteAllText(Path.Combine(folder, "sky-1.json"), "{}");
            var data = store.Load();
            Assert.IsTrue(data.Valid());
            Assert.AreEqual(1, data.next);
            Assert.AreEqual(data.endlessSeed, new ProfileStore(folder).Load().endlessSeed);
        }

        [Test]
        public void NewerSchemaCannotBeOverwrittenByAnOlderClient()
        {
            Assert.IsTrue(store.Save(new Observatory { next = 7 }));
            Assert.IsTrue(store.Save(new Observatory { version = 2, next = 8 }));
            var reader = new ProfileStore(folder);
            var older = reader.Load();
            Assert.AreEqual(7, older.next);
            Assert.IsTrue(reader.ReadOnly);
            Assert.IsFalse(reader.Save(older));
        }

        [Test]
        public void LegacyVersionIsUpgradedAndLockedThemesAreRejected()
        {
            Assert.IsTrue(store.Save(new Observatory { version = 0, next = 2 }));
            var invalid = new Observatory { next = 4 };
            invalid.prefs.theme = 1;
            Assert.IsFalse(invalid.Valid());
            Assert.IsTrue(store.Save(invalid));
            var loaded = new ProfileStore(folder).Load();
            Assert.AreEqual(1, loaded.version);
            Assert.AreEqual(2, loaded.next);
        }

        [Test]
        public void AbandonedReplayAndCampaignRestoreIndependentlyWithUndo()
        {
            var profile = new Observatory { next = 4, latest = Journey.Replay };
            var campaign = LevelGenerator.Campaign(4);
            var replay = LevelGenerator.Campaign(2);
            profile.campaign.Begin(campaign, 4);
            profile.replay.Begin(replay, 2);
            profile.replay.moves.Add(replay.solution[0]);
            profile.replay.hints = 1;
            Assert.IsTrue(store.Save(profile));
            var loaded = new ProfileStore(folder).Load();
            Assert.AreEqual(Journey.Replay, loaded.latest);
            Assert.AreEqual(0, loaded.campaign.Restore(4).Turn);
            var resumed = loaded.replay.Restore(2);
            Assert.AreEqual(1, resumed.Turn);
            Assert.IsTrue(resumed.Undo());
            Assert.AreEqual(replay.arrows.Count, resumed.RemainingCount);
            loaded.Finish(Journey.Replay, loaded.replay);
            Assert.AreEqual(4, loaded.next);
            Assert.AreEqual(0, loaded.unaided);
            Assert.AreEqual(1, loaded.solved);
            Assert.IsNotNull(loaded.campaign.Restore(4));
        }

        [Test]
        public void InvalidAndCompletedMoveHistoriesCannotResume()
        {
            var slot = new Expedition();
            var level = LevelGenerator.Campaign(3);
            slot.Begin(level, 3);
            Assert.IsNull(slot.Restore(2));
            slot.seed++;
            Assert.IsNull(slot.Restore(3));
            slot.Begin(level, 3);
            slot.moves.Add(-1);
            Assert.IsNull(slot.Restore(3));
            slot.Begin(level, 3);
            slot.moves.AddRange(level.solution);
            Assert.IsNull(slot.Restore(3));
            slot.layout = "{}";
            Assert.IsNull(slot.Restore(3));
        }

        [Test]
        public void DailyWinsAreUniqueAndSurviveDateChanges()
        {
            var data = store.Load();
            var level = LevelGenerator.Daily(new DateTime(2026, 12, 31));
            for (int i = 0; i < 2; ++i)
            {
                data.daily.Begin(level, 20261231);
                Assert.IsNull(data.daily.Restore(20270101));
                data.Finish(Journey.Daily, data.daily);
            }
            Assert.IsTrue(store.Save(data));
            var loaded = new ProfileStore(folder).Load();
            CollectionAssert.AreEqual(new[] { 20261231 }, loaded.dailyWins);
            Assert.AreEqual(1, loaded.next);
        }

        [Test]
        public void CompleteOnceUnlocksChapterAndEndlessAdvancesSeparately()
        {
            var data = new Observatory { next = 5, endlessSeed = 823 };
            var level = LevelGenerator.Campaign(5);
            data.campaign.Begin(level, 5);
            data.Finish(Journey.Campaign, data.campaign);
            data.Finish(Journey.Campaign, data.campaign);
            Assert.AreEqual(1, data.solved);
            Assert.AreEqual(1, data.unaided);
            Assert.AreEqual(5, data.Stars);
            Assert.AreEqual(1, data.Theme);
            data.prefs.theme = 0;
            Assert.AreEqual(0, data.Theme);
            data.endless.Begin(level, 1);
            data.Finish(Journey.Endless, data.endless);
            Assert.AreEqual(2, data.infinite);
            Assert.AreNotEqual(823, data.endlessSeed);
            Assert.AreEqual(5, data.Stars);
            var preview = data.Slot(Journey.Studio);
            preview.Begin(level, 6);
            data.Finish(Journey.Studio, preview);
            Assert.AreEqual(2, data.solved);
        }

        [Test]
        public void StarterSkiesAndCampaignRewardsKeepStableIds()
        {
            var data=new Observatory();
            for(int id=0;id<SkyBook.ThemeCount;id++)
            {
                data.prefs.theme=id;
                data.next=1;
                Assert.AreEqual(id==0 || id>=9,data.Valid());
                data.next=SkyBook.UnlockAt(id)+1;
                Assert.IsTrue(data.Valid());
                Assert.IsTrue(store.Save(data));
                Assert.AreEqual(id,new ProfileStore(folder).Load().Theme);
            }
            data.prefs.theme=-1;
            data.next=41;
            Assert.AreEqual(8,data.Theme);
            data.next=46;
            Assert.AreEqual(0,data.Theme);
            data.prefs.theme=SkyBook.ThemeCount;
            Assert.IsFalse(data.Valid());
        }

        [Test]
        public void AccessibilityAndMixerPreferencesSurviveReload()
        {
            var profile = new Observatory { next = 6 };
            profile.prefs = new Preferences
            {
                sound = false, vibration = false, haptics = false, bedtime = true,
                quietBedtime = false, reducedMotion = true, battery = true,
                master = .25f, music = .5f, ambience = .3f, effects = .6f,
                brightness = .45f, intensity = .8f, theme = 1
            };
            Assert.IsTrue(store.Save(profile));
            var prefs = new ProfileStore(folder).Load().prefs;
            Assert.AreEqual(JsonUtility.ToJson(profile.prefs), JsonUtility.ToJson(prefs));
            Assert.AreEqual(0, prefs.Motion);
            prefs.reducedMotion = false;
            Assert.AreEqual(.36f, prefs.Motion, .001f);
            prefs.bedtime = false;
            Assert.AreEqual(.8f, prefs.Motion, .001f);
        }
    }
}
