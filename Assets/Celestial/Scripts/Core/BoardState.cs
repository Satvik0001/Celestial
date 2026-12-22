using System;
using System.Collections.Generic;
using System.Text;
using System.Threading;

namespace Celestial
{
    public sealed class BoardState
    {
        public LevelData Level { get; }
        private readonly Dictionary<int, ArrowData> arrows = new Dictionary<int, ArrowData>();
        private readonly HashSet<int> removed = new HashSet<int>();
        private readonly int[] orbitPositions;
        private readonly int[] occupancy;
        private readonly TileData[] tileGrid;
        private int Index(Cell cell) => cell.y*Level.width+cell.x;
        private readonly List<int> history = new List<int>();
        private readonly Stack<Snapshot> undo = new Stack<Snapshot>();
        public int RemainingCount => arrows.Count - removed.Count;
        public bool IsComplete => RemainingCount == 0;
        public int Turn => history.Count;
        public IReadOnlyList<int> MoveHistory => history.AsReadOnly();

        private sealed class Snapshot
        {
            public readonly List<int> Ids = new List<int>();
            public int[] Orbits;
        }

        public BoardState(LevelData level)
        {
            Level = level ?? throw new ArgumentNullException(nameof(level));
            foreach (var arrow in level.arrows) arrows.Add(arrow.id, arrow);
            orbitPositions = new int[level.tiles.Count];
            occupancy = new int[level.width*level.height];
            tileGrid = new TileData[occupancy.Length];
        }

        public bool IsActive(int id) => arrows.ContainsKey(id) && !removed.Contains(id);
        public bool IsTileActive(TileData tile) => tile.type != TileType.Fragile || IsActive(tile.triggerId);
        public Cell GetTileCell(TileData tile)
        {
            int index = Level.tiles.IndexOf(tile);
            return tile.type == TileType.Orbit && index >= 0 && tile.orbit.Count > 0
                ? tile.orbit[orbitPositions[index]] : tile.cell;
        }

        private static bool IsObstacle(TileData tile) =>
            tile.type == TileType.Obstacle || tile.type == TileType.Orbit || tile.type == TileType.Fragile;

        private sealed class MovingArrow
        {
            public ArrowData Arrow;
            public Queue<Cell> Body;
            public Direction Direction;
            public ArrowRoute Route;
            public Cell? Portal;
            public Cell Head;
            public bool Done;
            public Cell Next;
            public HashSet<(Cell, Direction, Cell?)> Visited;
        }

        public MoveResult Preview(int id) => Preview(id,true);
        internal MoveResult Preview(int id,bool trace)
        {
            var result = new MoveResult();
            if (!IsActive(id)) { result.Reason = "Arrow has already escaped."; return result; }
            var group = new List<ArrowData> {arrows[id]};
            var first = arrows[id];
            if (first.twinId != 0)
            {
                if (!IsActive(first.twinId)) { result.Reason = "Twin is unavailable."; return result; }
                group.Add(arrows[first.twinId]);
                group.Sort((a,b) => a.id.CompareTo(b.id));
            }
            foreach (var arrow in group)
            {
                if (arrow.keyId != 0 && IsActive(arrow.keyId))
                {
                    result.Reason = "Release the key arrow first.";
                    result.BlockerId = arrow.keyId;
                    result.BlockedAt = arrows[arrow.keyId].Head;
                    return result;
                }
                int index = Level.constellationChain.IndexOf(arrow.id);
                if (index > 0 && IsActive(Level.constellationChain[index-1]))
                {
                    result.Reason = "Follow the constellation sequence.";
                    result.BlockerId = Level.constellationChain[index-1];
                    result.BlockedAt = arrows[result.BlockerId].Head;
                    return result;
                }
            }

            Array.Clear(occupancy,0,occupancy.Length);
            Array.Clear(tileGrid,0,tileGrid.Length);
            foreach (var arrow in Level.arrows)
                if (IsActive(arrow.id))
                    foreach (var cell in arrow.cells) occupancy[Index(cell)] = arrow.id;
            bool redirected=false;
            foreach (var tile in Level.tiles)
                if (IsTileActive(tile))
                {
                    tileGrid[Index(GetTileCell(tile))]=tile;
                    if(!IsObstacle(tile)) redirected=true;
                }
            var moving = new List<MovingArrow>();
            foreach (var arrow in group)
            {
                var route = new ArrowRoute { ArrowId = arrow.id };
                if(trace) route.HeadPath.Add(arrow.Head);
                result.Routes.Add(route);
                moving.Add(new MovingArrow { Arrow = arrow, Head = arrow.Head, Body = new Queue<Cell>(arrow.cells),
                    Direction = arrow.direction, Route = route,
                    Visited=redirected?new HashSet<(Cell, Direction, Cell?)>():null });
            }

            // Simultaneous ticks: vacate each tail before testing every new head.
            int running = moving.Count;
            while (running > 0)
            {
                foreach (var mover in moving)
                {
                    if (mover.Done) continue;
                    mover.Next=mover.Portal ?? (mover.Head+mover.Direction.Vector());
                    var tail = mover.Body.Dequeue();
                    if (Level.Contains(tail)) occupancy[Index(tail)] = 0;
                }

                if(moving.Count==2 && !moving[0].Done && !moving[1].Done &&
                    moving[0].Next==moving[1].Head && moving[1].Next==moving[0].Head)
                {
                    result.BlockedAt=moving[0].Next;
                    result.BlockerId=moving[1].Arrow.id;
                    result.Reason="Twin heads cross paths.";
                    return result;
                }
                foreach (var mover in moving)
                {
                    if (mover.Done) continue;
                    if (mover.Visited != null && Level.Contains(mover.Head) && !mover.Visited.Add((mover.Head, mover.Direction, mover.Portal)))
                    {
                        result.BlockedAt = mover.Head;
                        result.Reason = "The route forms a closed loop.";
                        return result;
                    }
                    bool jumping = mover.Portal.HasValue;
                    Cell next = mover.Portal ?? (mover.Head + mover.Direction.Vector());
                    mover.Portal = null;
                    if (Level.Contains(next))
                    {
                        int blocker=occupancy[Index(next)];
                        if (blocker!=0)
                        {
                            result.BlockedAt = next; result.BlockerId = blocker;
                            result.Reason = blocker == mover.Arrow.id ? "The arrow crosses its body." : "Another arrow blocks the path.";
                            return result;
                        }
                        TileData tile=tileGrid[Index(next)];
                        if (tile!=null)
                        {
                            if (IsObstacle(tile))
                            {
                                result.BlockedAt = next; result.Reason = "A star blocks the path.";
                                return result;
                            }
                            switch (tile.type)
                            {
                                case TileType.RotationClockwise: mover.Direction = (Direction)(((int)mover.Direction+1)%4); break;
                                case TileType.RotationCounterclockwise: mover.Direction = (Direction)(((int)mover.Direction+3)%4); break;
                                case TileType.Gravity: mover.Direction = tile.direction; break;
                                case TileType.Wormhole: if (!jumping) mover.Portal = tile.destination; break;
                            }
                        }
                        occupancy[Index(next)]=mover.Arrow.id;
                    }
                    if(trace)
                    {
                        if (jumping) mover.Route.PortalSteps.Add(mover.Route.HeadPath.Count);
                        mover.Route.HeadPath.Add(next);
                    }
                    mover.Head = next;
                    mover.Body.Enqueue(next);
                    bool inside = false;
                    foreach (var bodyCell in mover.Body)
                        if (Level.Contains(bodyCell)) { inside = true; break; }
                    if (!inside) { mover.Done = true; running--; }
                }
            }
            result.Success = true;
            return result;
        }

        public MoveResult TryMove(int id) => TryMove(id,true);
        internal MoveResult TryMove(int id,bool trace)
        {
            var result = Preview(id,trace);
            if (!result.Success) return result;
            var snapshot = new Snapshot { Orbits = (int[])orbitPositions.Clone() };
            foreach (var route in result.Routes)
            {
                removed.Add(route.ArrowId);
                snapshot.Ids.Add(route.ArrowId);
            }
            // Occupied destinations stall an orbit for this turn. Orbit tracks may not overlap.
            var occupied = new HashSet<Cell>();
            foreach (var arrow in Level.arrows)
                if (IsActive(arrow.id)) foreach (var cell in arrow.cells) occupied.Add(cell);
            for (int i = 0; i < Level.tiles.Count; i++)
            {
                var tile = Level.tiles[i];
                if (tile.type != TileType.Orbit || tile.orbit.Count < 2) continue;
                int next = (orbitPositions[i]+1)%tile.orbit.Count;
                if (!occupied.Contains(tile.orbit[next])) orbitPositions[i] = next;
            }
            undo.Push(snapshot);
            history.Add(id);
            return result;
        }

        public bool Undo()
        {
            if (undo.Count == 0) return false;
            var snapshot = undo.Pop();
            foreach (int id in snapshot.Ids) removed.Remove(id);
            Array.Copy(snapshot.Orbits, orbitPositions, orbitPositions.Length);
            history.RemoveAt(history.Count-1);
            return true;
        }

        public void Restart() { while (Undo()) { } }
        public int Hint(CancellationToken cancellationToken = default)
        {
            var result = PuzzleSolver.Solve(this, cancellationToken);
            return result.Solved && result.Moves.Count > 0 ? result.Moves[0] : 0;
        }

        /// <summary>
        /// A hint that skips arrows the player has already been shown. Prefers the solver's own next move; otherwise any other
        /// arrow that can move right now and still leaves the puzzle solvable. Returns 0 when there is no such arrow.
        /// </summary>
        public int Hint(ICollection<int> excluded, CancellationToken cancellationToken = default)
        {
            var result = PuzzleSolver.Solve(this, cancellationToken);
            if (!result.Solved) return 0;
            foreach (int id in result.Moves)
            {
                if (excluded != null && excluded.Contains(id)) continue;
                if (!Preview(id,false).Success) continue;
                if (id == result.Moves[0]) return id;
                // A different first move must not strand the puzzle (orbit tiles can make order matter).
                if (!TryMove(id,false).Success) continue;
                bool stillSolvable;
                try { stillSolvable = PuzzleSolver.Solve(this, cancellationToken).Solved || IsComplete; }
                finally { Undo(); }
                if (stillSolvable) return id;
            }
            return 0;
        }

        internal string StateKey()
        {
            var key = new StringBuilder();
            foreach (var arrow in Level.arrows) key.Append(IsActive(arrow.id) ? '1' : '0');
            foreach (int position in orbitPositions) key.Append(':').Append(position);
            return key.ToString();
        }
    }
}


