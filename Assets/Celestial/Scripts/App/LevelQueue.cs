using System;
using System.Threading;
using System.Threading.Tasks;

namespace Celestial
{
    // At most one pending puzzle. Only pure values cross the worker boundary.
    public sealed class LevelQueue : IDisposable
    {
        readonly SkyBook book;
        CancellationTokenSource source;
        Task<LevelData> pending;
        int requested;
        Journey journey;
        public LevelQueue(SkyBook book) => this.book = book;

        public Task<LevelData> Request(Journey mode, int index, int endlessSeed)
        {
            if (pending != null && requested == index && journey == mode) return pending;
            Dispose();
            journey = mode;
            requested = index;
            int seed = book.campaignSeed;
            int number = mode == Journey.Daily ? 35 : mode == Journey.Endless ? 21 + (index - 1) % 100 : index;
            var config = LevelGenerator.ConfigForLevel(number, mode == Journey.Daily ? null : book.progression);
            config.seed = mode == Journey.Daily ? index : mode == Journey.Endless ? endlessSeed : unchecked(seed * 397 ^ index);
            if (mode == Journey.Daily) config.levelId = 0;
            source = new CancellationTokenSource();
            var token = source.Token;
            pending = Task.Run(() =>
            {
                token.ThrowIfCancellationRequested();
                LevelData puzzle = number <= 5 ? LevelGenerator.Campaign(number,seed) : LevelGenerator.Generate(config,token);
                token.ThrowIfCancellationRequested();
                if (LevelValidator.Validate(puzzle).Count == 0) return puzzle;
                var fallback = LevelGenerator.Campaign(1 + Math.Abs(index % 5),seed);
                if (LevelValidator.Validate(fallback).Count > 0) throw new InvalidOperationException("Invalid fallback.");
                return fallback;
            },token);
            return pending;
        }

        public void Dispose()
        {
            source?.Cancel();
            source?.Dispose();
            source = null;
            pending = null;
        }
    }
}
