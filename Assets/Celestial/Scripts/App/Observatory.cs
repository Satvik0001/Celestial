using System;
using System.Collections.Generic;
using UnityEngine;

namespace Celestial
{
    public enum Journey { Campaign, Daily, Endless, Replay, Studio }

    [Serializable]
    public sealed class Preferences
    {
        public float master = .8f, music = .46f, effects = .75f, ambience = .45f;
        public float brightness = .95f, intensity = .85f;
        public bool sound = true, vibration = true, haptics = true, quietBedtime = true;
        public bool bedtime, reducedMotion, battery;
        public int theme = -1;
        public float Motion => reducedMotion ? 0 : intensity * (bedtime ? .45f : 1);
    }

    [Serializable]
    public sealed class Expedition
    {
        public int index, seed, hints, undos, continues;
        public int hearts = Economy.MaxHearts;
        public string layout;
        public List<int> moves = new List<int>();

        public void Begin(LevelData data, int number)
        {
            index = number;
            seed = data.seed;
            layout = JsonUtility.ToJson(data);
            moves.Clear();
            hints = 0;
            undos = 0;
            continues = 0;
            hearts = Economy.MaxHearts;
        }

        public BoardState Restore(int number)
        {
            if (index != number || string.IsNullOrEmpty(layout)) return null;
            try
            {
                var data = JsonUtility.FromJson<LevelData>(layout);
                if (data.seed != seed || LevelValidator.Validate(data).Count > 0) return null;
                var state = new BoardState(data);
                if (moves == null || moves.Count > data.arrows.Count) return null;
                foreach (int id in moves)
                    if (!state.TryMove(id).Success) return null;
                return state.IsComplete ? null : state;
            }
            catch (Exception) { return null; }
        }
    }

    [Serializable]
    public sealed class Observatory
    {
        public int version = 1, next = 1, infinite = 1, endlessSeed;
        public int solved, hints, releases, undos, unaided;
        // Stardust: the single currency. Earned by clearing levels, spent on hints and undos.
        public List<string> seenTips = new List<string>();
        public int stardust = Economy.StartingStardust, lifetimeStardust = Economy.StartingStardust;
        public bool introduced;
        public Preferences prefs = new Preferences();
        public Expedition campaign = new Expedition(), daily = new Expedition(), endless = new Expedition(), replay = new Expedition();
        public List<int> dailyWins = new List<int>();
        public Journey latest;
        [NonSerialized] public Reward lastReward;
        public int Stars => next - 1;
        public int Chapter => (Stars / 5) % SkyBook.Chapters;
        public bool HasTheme(int id) => id>=0 && id<SkyBook.ThemeCount && Stars>=SkyBook.UnlockAt(id);
        public int Theme => prefs.theme < 0 ? Chapter : prefs.theme;
        public Expedition Slot(Journey mode) => mode switch
        {
            Journey.Daily => daily,
            Journey.Endless => endless,
            Journey.Replay => replay,
            Journey.Campaign => campaign,
            _ => new Expedition()
        };

        public bool CanAfford(int cost) => cost <= 0 || stardust >= cost;

        public bool Spend(int cost)
        {
            if (cost <= 0) return true;
            if (stardust < cost) return false;
            stardust -= cost;
            return true;
        }

        public void Earn(int amount)
        {
            if (amount <= 0) return;
            stardust = (int)Math.Min(int.MaxValue / 2, (long)stardust + amount);
            lifetimeStardust = (int)Math.Min(int.MaxValue / 2, (long)lifetimeStardust + amount);
        }

        public void Finish(Journey mode, Expedition slot, LevelData level = null)
        {
            if (mode == Journey.Studio || string.IsNullOrEmpty(slot.layout)) return;
            // Decide first-clear before the progress counters move, then pay out exactly once.
            bool firstClear = (mode == Journey.Campaign && next == slot.index) ||
                              (mode == Journey.Daily && !dailyWins.Contains(slot.index)) ||
                              (mode == Journey.Endless && infinite == slot.index);
            lastReward = level == null ? null : Economy.Calculate(mode, level, slot.hints, slot.undos, firstClear);
            if (lastReward != null) Earn(lastReward.total);
            if (mode == Journey.Campaign && next == slot.index) next++;
            if (mode == Journey.Daily && !dailyWins.Contains(slot.index)) dailyWins.Add(slot.index);
            if (mode == Journey.Endless && infinite == slot.index)
            {
                infinite++;
                endlessSeed = unchecked(endlessSeed * 1664525 + 1013904223);
            }
            solved++;
            if (slot.hints == 0) unaided++;
            latest = Journey.Campaign;
            slot.layout = "";
            slot.moves.Clear();
        }

        public bool Valid()
        {
            return next > 0 && infinite > 0 && stardust >= 0 && lifetimeStardust >= 0 && prefs != null && prefs.theme >= -1 &&
                (prefs.theme == -1 || HasTheme(prefs.theme)) && dailyWins != null &&
                campaign?.moves != null && daily?.moves != null && endless?.moves != null && replay?.moves != null;
        }
    }
}
