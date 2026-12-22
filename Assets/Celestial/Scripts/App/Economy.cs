using System;

namespace Celestial
{
    /// <summary>What a cleared level paid out, kept so the victory page can itemise it.</summary>
    [Serializable]
    public sealed class Reward
    {
        public int basePay, arrowPay, difficultyPay, flawless, total;
        public bool repeat;
    }

    /// <summary>
    /// Stardust rules in one place. Earnings scale with how big and hard the cleared level was; spending is
    /// deliberately cheaper than one level's pay so help is always affordable after a win, but never free.
    /// </summary>
    public static class Economy
    {
        public const int StartingStardust = 50;
        // Tapping a blocked arrow costs a heart; at zero the run is lost (no stardust is paid for a lost run).
        public const int MaxHearts = 3;
        public const int ContinueBase = 20, ContinuePerArrow = 2;
        public const float ContinueRepeatStep = .5f;
        public const int UndoCost = 6;
        public const int HintBase = 12, HintStep = 4, HintCap = 40;
        // Campaign levels up to this number teach the controls, so help is free there.
        public const int FreeTutorialLevels = 5;
        public const float FlawlessBonus = .25f, ReplayShare = .2f;
        public const int MinimumReplayPay = 3;

        /// <summary>Hints get pricier each time they are used on the same level: 12, 16, 20 ... up to 40.</summary>
        public static int HintCost(int hintsAlreadyUsed) => Math.Min(HintCap, HintBase + HintStep * Math.Max(0, hintsAlreadyUsed));

        /// <summary>Price of refilling to full hearts and resuming: (20 + 2 per arrow), +50% for each earlier continue on the same level.</summary>
        public static int ContinueCost(int arrowCount, int continuesUsed) =>
            (int)Math.Round((ContinueBase + ContinuePerArrow * Math.Max(0, arrowCount)) * (1 + ContinueRepeatStep * Math.Max(0, continuesUsed)));

        public static bool IsFree(Journey mode, int number) =>
            mode == Journey.Studio || (mode == Journey.Campaign && number <= FreeTutorialLevels);

        public static int ModePay(Journey mode) => mode switch
        {
            Journey.Daily => 30,
            Journey.Campaign => 15,
            Journey.Endless => 12,
            _ => 10
        };

        /// <summary>
        /// Pay = mode base + 2 per arrow + difficulty/8, plus 25% when the level was cleared with no hints and no undos.
        /// A repeat clear (replaying something already solved) pays 20% of the subtotal with no bonus, so farming is slow.
        /// </summary>
        public static Reward Calculate(Journey mode, LevelData level, int hintsUsed, int undosUsed, bool firstClear)
        {
            var reward = new Reward
            {
                basePay = ModePay(mode),
                arrowPay = level.arrows.Count * 2,
                difficultyPay = (int)Math.Floor(Math.Max(0, level.difficulty) / 8f),
                repeat = !firstClear
            };
            int subtotal = reward.basePay + reward.arrowPay + reward.difficultyPay;
            if (!firstClear)
            {
                reward.total = Math.Max(MinimumReplayPay, (int)Math.Round(subtotal * ReplayShare));
                return reward;
            }
            if (hintsUsed == 0 && undosUsed == 0) reward.flawless = (int)Math.Ceiling(subtotal * FlawlessBonus);
            reward.total = subtotal + reward.flawless;
            return reward;
        }
    }
}
