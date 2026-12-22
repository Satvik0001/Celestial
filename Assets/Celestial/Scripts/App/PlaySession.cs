using System;
using System.Collections.Generic;

namespace Celestial
{
    // One command boundary for persistence, undo and completion, independent of rendering time.
    public sealed class PlaySession
    {
        public Journey Mode { get; }
        public int Number { get; }
        public BoardState Board { get; }
        public Expedition Slot { get; }
        readonly Observatory profile;

        public PlaySession(Observatory profile, Journey mode, int index, BoardState board, bool restored)
        {
            this.profile = profile;
            Mode = mode;
            Number = index;
            Board = board;
            Slot = profile.Slot(mode);
            if (!restored) Slot.Begin(board.Level,index);
            if (mode != Journey.Studio) profile.latest = mode;
        }

        public MoveResult Move(int id)
        {
            var result = Board.TryMove(id);
            if (!result.Success) return result;
            Slot.moves.Add(id);
            if (Mode != Journey.Studio) profile.releases += result.Routes.Count;
            if (Board.IsComplete) profile.Finish(Mode,Slot,Board.Level);
            return result;
        }

        public bool Free => Economy.IsFree(Mode,Number);
        // Hearts apply everywhere except the tutorial levels and studio previews.
        public bool UsesHearts => !Free;
        public int Hearts => Slot.hearts;
        public bool Lost => UsesHearts && Slot.hearts<=0 && !Board.IsComplete;
        public int ContinueCost => Economy.ContinueCost(Board.Level.arrows.Count,Slot.continues);

        /// <summary>Takes one heart for a blocked tap. Returns true when that was the last one.</summary>
        public bool LoseHeart()
        {
            if (!UsesHearts || Board.IsComplete) return false;
            if (Slot.hearts>0) Slot.hearts--;
            return Slot.hearts<=0;
        }

        /// <summary>Pays stardust to refill the hearts and keep all progress.</summary>
        public bool Continue()
        {
            if (!Lost || !profile.Spend(ContinueCost)) return false;
            Slot.continues++;
            Slot.hearts=Economy.MaxHearts;
            return true;
        }
        public int Stardust => profile.stardust;
        public int UndoCost => Free ? 0 : Economy.UndoCost;
        public int HintCost => Free ? 0 : Economy.HintCost(Slot.hints);
        public Reward LastReward => profile.lastReward;

        // Spending happens only after the action actually succeeds, so a refused undo or an empty hint costs nothing.
        public bool Undo()
        {
            if (Board.IsComplete || Board.Turn == 0 || !profile.CanAfford(UndoCost)) return false;
            if (!Board.Undo()) return false;
            profile.Spend(UndoCost);
            Slot.moves.RemoveAt(Slot.moves.Count-1);
            Slot.undos++;
            if (Mode != Journey.Studio) profile.undos++;
            return true;
        }

        public void Restart()
        {
            if (Board.IsComplete) return;
            Board.Restart();
            Slot.moves.Clear();
            Slot.hearts=Economy.MaxHearts;
            Slot.continues=0;
        }

        public int Hint(ICollection<int> alreadyShown = null)
        {
            if (!profile.CanAfford(HintCost)) return 0;
            int id = Board.Hint(alreadyShown);
            if (id != 0)
            {
                profile.Spend(HintCost);
                Slot.hints++;
                if (Mode != Journey.Studio) profile.hints++;
            }
            return id;
        }

        public string Name => Mode switch
        {
            Journey.Daily => "Daily puzzle",
            Journey.Endless => "Endless " + Number,
            Journey.Studio => "Studio preview",
            _ => "Level " + Number
        };

        // First-time mechanic introductions: (id, title, body), or null when nothing new appears.
        public static bool Tip(LevelData level,bool hearts,System.Collections.Generic.ICollection<string> seen,out string id,out string title,out string body)
        {
            id=title=body=null;
            string[] pick=null;
            if (level.constellationChain.Count>0) pick=new[]{"chain","Star chain","Release the marked stars in order, fewest dots first."};
            foreach (var arrow in level.arrows)
            {
                if (pick!=null) break;
                if (arrow.twinId>0 && !seen.Contains("twin")) pick=new[]{"twin","Linked arrows","Linked arrows only fly when both have a clear path."};
                else if (arrow.keyId>0 && !seen.Contains("key")) pick=new[]{"key","Locks and keys","Release the key arrow first to unlock the locked one."};
            }
            if (pick==null || seen.Contains(pick[0]))
            {
                pick=null;
                foreach (var tile in level.tiles)
                {
                    string[] t=tile.type switch
                    {
                        TileType.Wormhole=>new[]{"wormhole","Portals","Arrows entering a portal come out of the other one."},
                        TileType.Orbit=>new[]{"orbit","Moving stars","The moon moves one step after every turn."},
                        TileType.Fragile=>new[]{"fragile","Split stars","A split star fades once its key arrow escapes."},
                        TileType.Gravity=>new[]{"gravity","Gravity circle","The circle redirects arrows along its point."},
                        TileType.RotationClockwise=>new[]{"rotation","Turn stars","A turn star bends arrow paths as they pass over it."},
                        TileType.RotationCounterclockwise=>new[]{"rotation","Turn stars","A turn star bends arrow paths as they pass over it."},
                        _=>null
                    };
                    if (t!=null && !seen.Contains(t[0])) { pick=t; break; }
                }
                if (pick==null && level.tiles.Count>0 && !seen.Contains("obstacle")) pick=new[]{"obstacle","Blocking stars","Circled stars block the way. Plan around them."};
            }
            if (pick==null && hearts && !seen.Contains("hearts")) pick=new[]{"hearts","Three hearts","Tapping a blocked arrow costs a heart. Lose all three and you can continue with stardust or retry."};
            if (pick==null || seen.Contains(pick[0])) return false;
            id=pick[0]; title=pick[1]; body=pick[2];
            return true;
        }

        public static string Guide(LevelData level)
        {
            if (level.constellationChain.Count > 0) return "Release marked stars in order, fewest dots first.";
            foreach (var arrow in level.arrows)
            {
                if (arrow.twinId > 0) return "Linked arrows need two clear paths.";
                if (arrow.keyId > 0) return "Release the key before the locked arrow.";
            }
            foreach (var tile in level.tiles)
            {
                switch (tile.type)
                {
                    case TileType.Wormhole: return "Follow the dots to the other portal.";
                    case TileType.Orbit: return "The moon moves toward the dotted end after each turn.";
                    case TileType.Fragile: return "The split star fades when its key escapes.";
                    case TileType.Gravity: return "The circle redirects arrows along its point.";
                    case TileType.RotationClockwise: return "A turn star bends paths clockwise.";
                    case TileType.RotationCounterclockwise: return "A turn star bends paths counterclockwise.";
                }
            }
            if (level.tiles.Count > 0) return "Circled stars block the way.";
            return level.levelId switch
            {
                1 => "Tap the glowing arrow to send it skyward.",
                2 => "Release arrows with an open path ahead.",
                3 => "Tap anywhere along an arrow to release it.",
                4 => "Each tail follows its head around every bend.",
                5 => "Try a hint whenever you need one.",
                _ => ""
            };
        }
    }
}
