using System;
using System.Collections.Generic;
using System.Threading;

namespace Celestial
{
    public sealed class SolveResult
    {
        public bool Solved { get; internal set; }
        public List<int> Moves { get; } = new List<int>();
        public int StatesVisited { get; internal set; }
        public bool LimitReached { get; internal set; }
    }

    public static class PuzzleSolver
    {
        public static SolveResult Solve(BoardState board, CancellationToken cancellationToken = default, int maxStates = 10000)
        {
            var result = new SolveResult();
            bool dynamic = board.Level.tiles.Exists(tile => tile.type == TileType.Orbit);
            if (!dynamic)
            {
                int initialTurn=board.Turn;
                try
                {
                    while(!board.IsComplete)
                    {
                        cancellationToken.ThrowIfCancellationRequested();
                        if(result.StatesVisited++>=maxStates) { result.LimitReached=true; break; }
                        bool moved=false;
                        foreach(var arrow in board.Level.arrows)
                        {
                            if(!board.IsActive(arrow.id) || (arrow.twinId!=0 && arrow.id>arrow.twinId)) continue;
                            if(!board.TryMove(arrow.id,false).Success) continue;
                            result.Moves.Add(arrow.id);moved=true;break;
                        }
                        if(!moved) break;
                    }
                    result.Solved=board.IsComplete;
                }
                finally { while(board.Turn>initialTurn) board.Undo(); }
            }
            else result.Solved = Search(board, result, new HashSet<string>(), maxStates, cancellationToken);
            if (!result.Solved) result.Moves.Clear();
            return result;
        }

        private static bool Search(BoardState board, SolveResult result, HashSet<string> failed,
            int limit, CancellationToken token)
        {
            token.ThrowIfCancellationRequested();
            if (board.IsComplete) return true;
            if (result.StatesVisited >= limit) { result.LimitReached = true; return false; }
            string key = board.StateKey();
            if (failed.Contains(key)) return false;
            result.StatesVisited++;
            foreach (var arrow in board.Level.arrows)
            {
                if (!board.IsActive(arrow.id) || (arrow.twinId != 0 && arrow.id > arrow.twinId)) continue;
                if (!board.TryMove(arrow.id,false).Success) continue;
                result.Moves.Add(arrow.id);
                bool solved;
                try { solved = Search(board, result, failed, limit, token); }
                finally { board.Undo(); }
                if (solved) return true;
                result.Moves.RemoveAt(result.Moves.Count-1);
                if (result.LimitReached) return false;
            }
            failed.Add(key);
            return false;
        }
    }

    public static class LevelValidator
    {
        public static List<string> Validate(LevelData level)
        {
            var errors = ValidateGeometry(level);
            if (errors.Count == 0 && !PuzzleSolver.Solve(new BoardState(level)).Solved)
                errors.Add("No solution was found within the solver limit.");
            return errors;
        }

        public static List<string> ValidateGeometry(LevelData level)
        {
            var errors = new List<string>();
            if (level == null || level.width < 1 || level.height < 1 || level.width > 64 || level.height > 64)
            { errors.Add("Grid dimensions must be between 1 and 64."); return errors; }
            if (level.arrows == null || level.arrows.Count == 0 || level.tiles == null || level.constellationChain == null)
            { errors.Add("Level data is incomplete."); return errors; }
            var cells = new HashSet<Cell>();
            var ids = new Dictionary<int, ArrowData>();
            foreach (var arrow in level.arrows)
            {
                if (arrow == null || arrow.id <= 0 || ids.ContainsKey(arrow.id))
                { errors.Add("Arrow IDs must be positive and unique."); continue; }
                ids.Add(arrow.id, arrow);
                if (arrow.cells == null || arrow.cells.Count == 0 || !Enum.IsDefined(typeof(Direction), arrow.direction))
                { errors.Add($"Arrow {arrow.id} has invalid geometry."); continue; }
                for (int i = 0; i < arrow.cells.Count; i++)
                {
                    var cell = arrow.cells[i];
                    if (!level.Contains(cell) || !cells.Add(cell)) errors.Add($"Arrow {arrow.id} overlaps or is outside the grid at {cell}.");
                    if (i > 0)
                    {
                        var delta = cell - arrow.cells[i-1];
                        if (Math.Abs(delta.x)+Math.Abs(delta.y) != 1) errors.Add($"Arrow {arrow.id} is not contiguous.");
                    }
                }
                if (arrow.cells.Count > 1 && arrow.Head-arrow.cells[arrow.cells.Count-2] != arrow.direction.Vector())
                    errors.Add($"Arrow {arrow.id} direction must align with its head segment.");
            }
            foreach (var arrow in ids.Values)
            {
                if (arrow.keyId != 0 && (arrow.keyId == arrow.id || !ids.ContainsKey(arrow.keyId)))
                    errors.Add($"Arrow {arrow.id} has an invalid key.");
                if (arrow.twinId != 0 && (arrow.twinId == arrow.id || !ids.TryGetValue(arrow.twinId, out var twin) || twin.twinId != arrow.id))
                    errors.Add($"Arrow {arrow.id} has an invalid twin.");
            }
            var chain = new HashSet<int>();
            foreach (int id in level.constellationChain)
                if (!ids.ContainsKey(id) || !chain.Add(id)) errors.Add("Constellation sequence contains an invalid ID.");

            var tileCells = new HashSet<Cell>();
            foreach (var tile in level.tiles)
            {
                if (tile == null || !Enum.IsDefined(typeof(TileType),tile.type)) { errors.Add("Unknown tile."); continue; }
                if (!level.Contains(tile.cell) || !tileCells.Add(tile.cell) || cells.Contains(tile.cell))
                    errors.Add($"Invalid tile position {tile.cell}.");
                if (tile.type == TileType.Fragile && !ids.ContainsKey(tile.triggerId))
                    errors.Add("Fragile star requires an existing trigger arrow.");
                if (tile.type == TileType.Gravity && !Enum.IsDefined(typeof(Direction),tile.direction))
                    errors.Add("Gravity requires a direction.");
                if (tile.type == TileType.Orbit)
                {
                    if (tile.orbit == null || tile.orbit.Count < 2 || tile.orbit[0] != tile.cell)
                    { errors.Add("Orbit requires at least two positions, starting at the tile cell."); continue; }
                    for (int i=1; i<tile.orbit.Count; i++)
                        if (!level.Contains(tile.orbit[i]) || !tileCells.Add(tile.orbit[i]))
                            errors.Add("Orbit tracks must remain on-grid and separate from other tiles.");
                }
                if (tile.type == TileType.Wormhole && (tile.destination == tile.cell ||
                    !level.tiles.Exists(other => other != null && other.type == TileType.Wormhole
                        && other.cell == tile.destination && other.destination == tile.cell)))
                    errors.Add("Every wormhole needs a distinct reciprocal partner.");
            }
            return errors;
        }
    }

    public static class DifficultyEvaluator
    {
        public static float Evaluate(LevelData level) => Evaluate(level,out _,out _);
        internal static float Evaluate(LevelData level,out int initial,out int maxDepth)
        {
            initial=0; maxDepth=1;
            var board = new BoardState(level);
            var solution = PuzzleSolver.Solve(board);
            if (!solution.Solved) return 100f;
            int length = 0, bends = 0, choices = 0, blocked = 0;
            var depth = new Dictionary<int,int>();

            foreach (var arrow in level.arrows)
            {
                length += arrow.cells.Count;
                for (int i=2;i<arrow.cells.Count;i++)
                    if (arrow.cells[i]-arrow.cells[i-1] != arrow.cells[i-1]-arrow.cells[i-2]) bends++;
                depth.Add(arrow.id,1);
            }
            foreach (int id in solution.Moves)
            {
                foreach (var arrow in level.arrows)
                {
                    if (!board.IsActive(arrow.id)) continue;
                    var preview = board.Preview(arrow.id,false);
                    if (preview.Success) { choices++; if(board.Turn==0) initial++; }
                    else
                    {
                        blocked++;
                        if (preview.BlockerId == id)
                        {
                            depth[arrow.id] = Math.Max(depth[arrow.id],depth[id]+1);
                            maxDepth = Math.Max(maxDepth,depth[arrow.id]);
                        }
                    }
                }
                board.TryMove(id,false);
            }
            float count = level.arrows.Count;
            float dependency = blocked / (float)Math.Max(1, choices+blocked);
            float density = length / (float)(level.width*level.height);
            return Math.Min(100f, count*1.15f + length/count*2f + bends*0.55f + density*10f
                + dependency*24f + maxDepth*1.8f + level.tiles.Count*1.6f
                + level.arrows.FindAll(a=>a.twinId!=0 || a.keyId!=0).Count*2f + level.constellationChain.Count);
        }
    }
}



