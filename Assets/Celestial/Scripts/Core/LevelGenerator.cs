using System;
using System.Collections.Generic;
using System.Threading;

namespace Celestial
{
    [Serializable]
    public sealed class GenerationConfig
    {
        public int width = 7, height = 8, arrowCount = 9, minLength = 2, maxLength = 5, maxBends = 3;
        public float density = .56f, fill = .86f;
        public int shape = -1;
        public int minDependencyDepth = 2, maxInitialMoves = 5, obstacleCount;
        public float specialProbability, targetDifficulty = 30;
        public int seed, levelId, maxAttempts = 6, maxSolverStates = 10000;
        public bool allowTwins = true, allowLocks = true, allowRotation = true, allowWormholes = true;
        public bool allowOrbit = true, allowFragile = true, allowConstellation = true, allowGravity = true;
    }

    [Serializable]
    public sealed class ProgressionBand
    {
        public int firstLevel;
        public GenerationConfig config = new GenerationConfig();
    }

        /// <summary>Silhouettes the arrows are packed into, so every generated board reads as a picture.</summary>
    internal static class ShapeMasks
    {
        public const int Count = 15;
        // Shapes that stay recognisable on very small boards.
        public static readonly int[] Simple = { 0, 1, 2, 3, 4, 5 };

        private static readonly float[][] Star =
        {
            P(0,1),P(.22f,.31f),P(.95f,.31f),P(.36f,-.12f),P(.59f,-.81f),P(0,-.38f),P(-.59f,-.81f),P(-.36f,-.12f),P(-.95f,.31f),P(-.22f,.31f)
        };
        private static readonly float[][] Triangle = { P(0,.95f),P(-.95f,-.9f),P(.95f,-.9f) };
        private static readonly float[][] House = { P(0,1),P(.98f,.18f),P(.72f,.18f),P(.72f,-.95f),P(-.72f,-.95f),P(-.72f,.18f),P(-.98f,.18f) };
        private static readonly float[][] Arrow = { P(0,1),P(.92f,.12f),P(.4f,.12f),P(.4f,-1),P(-.4f,-1),P(-.4f,.12f),P(-.92f,.12f) };
        private static readonly float[][] Hourglass = { P(-.92f,.96f),P(.92f,.96f),P(.12f,0),P(.92f,-.96f),P(-.92f,-.96f),P(-.12f,0) };
        private static readonly float[][] Bolt = { P(.25f,1),P(-.7f,-.05f),P(-.08f,-.05f),P(-.3f,-1),P(.72f,.1f),P(.08f,.1f) };
        private static readonly float[][] TreeTop = { P(0,1),P(.78f,.15f),P(-.78f,.15f) };
        private static readonly float[][] TreeMid = { P(0,.55f),P(.98f,-.45f),P(-.98f,-.45f) };
        private static readonly float[][] FishTail = { P(.5f,0),P(1,.55f),P(1,-.55f) };
        private static float[] P(float x, float y) => new[] { x, y };

        public static bool[,] Build(int shape, int w, int h)
        {
            var mask = new bool[w, h];
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                    mask[x, y] = Inside(shape, (x + .5f) / w * 2 - 1, (y + .5f) / h * 2 - 1);
            return LargestComponent(mask, w, h);
        }

        private static bool Inside(int shape, float u, float v)
        {
            float au = Math.Abs(u), av = Math.Abs(v);
            switch (shape)
            {
                case 0: { float x = u * 1.22f, y = v * 1.18f + .12f, a = x * x + y * y - 1; return a * a * a - x * x * y * y * y <= 0; } // heart
                case 1: return u * u + v * v <= 1.02f;                                           // circle
                case 2: return au + av <= 1.08f;                                                 // diamond
                case 3: return au <= .4f || av <= .4f;                                           // plus
                case 4: return Poly(Triangle, u, v);                                             // triangle
                case 5: return Poly(House, u, v);                                                // house
                case 6: return Poly(Star, u, v);                                                 // star
                case 7: return Poly(Arrow, u, v);                                                // arrow
                case 8: return Poly(Hourglass, u, v);                                            // hourglass
                case 9: return u * u + v * v <= 1.02f && (u - .5f) * (u - .5f) + (v - .1f) * (v - .1f) > .62f; // crescent
                case 10: return u * u + v * v <= 1.05f && u * u + v * v >= .16f;                 // ring
                case 11: return Poly(Bolt, u, v);                                                // lightning
                case 12: return Poly(TreeTop, u, v) || Poly(TreeMid, u, v) || (au <= .2f && v <= -.4f && v >= -1); // tree
                case 13: // butterfly
                    return Sq((au - .52f) / .5f) + Sq((v - .38f) / .62f) <= 1 ||
                           Sq((au - .4f) / .42f) + Sq((v + .5f) / .46f) <= 1 || (au <= .1f && av <= .75f);
                default: // fish
                    return Sq((u + .2f) / .8f) + Sq(v / .6f) <= 1 || Poly(FishTail, u, v);
            }
        }

        private static float Sq(float v) => v * v;

        private static bool Poly(float[][] points, float u, float v)
        {
            bool inside = false;
            for (int i = 0, j = points.Length - 1; i < points.Length; j = i++)
            {
                float xi = points[i][0], yi = points[i][1], xj = points[j][0], yj = points[j][1];
                if ((yi > v) != (yj > v) && u < (xj - xi) * (v - yi) / (yj - yi) + xi) inside = !inside;
            }
            return inside;
        }

        private static bool[,] LargestComponent(bool[,] mask, int w, int h)
        {
            var seen = new bool[w, h];
            var best = new List<Cell>();
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    if (!mask[x, y] || seen[x, y]) continue;
                    var comp = new List<Cell>();
                    var stack = new Stack<Cell>();
                    stack.Push(new Cell(x, y)); seen[x, y] = true;
                    while (stack.Count > 0)
                    {
                        var c = stack.Pop(); comp.Add(c);
                        for (int d = 0; d < 4; d++)
                        {
                            var n = c + ((Direction)d).Vector();
                            if (n.x < 0 || n.y < 0 || n.x >= w || n.y >= h || !mask[n.x, n.y] || seen[n.x, n.y]) continue;
                            seen[n.x, n.y] = true; stack.Push(n);
                        }
                    }
                    if (comp.Count > best.Count) best = comp;
                }
            var result = new bool[w, h];
            foreach (var c in best) result[c.x, c.y] = true;
            return result;
        }
    }


    public static class LevelGenerator
    {
        public const int Version = 1;
        // Fixed xorshift algorithm, independent of framework Random implementations.
        private sealed class RandomSource
        {
            private uint state;
            public RandomSource(int seed) { state = unchecked((uint)seed) ^ 0x9E3779B9u; if (state == 0) state = 1; }
            public int Next(int count)
            {
                state ^= state << 13; state ^= state >> 17; state ^= state << 5;
                return (int)(state % (uint)count);
            }
            public float Unit() => Next(1000000) / 1000000f;
        }

        public static GenerationConfig ConfigForLevel(int level, List<ProgressionBand> bands = null)
        {
            ProgressionBand selected = null;
            if (bands != null)
                foreach (var band in bands)
                    if (band != null && band.config != null && band.firstLevel <= level &&
                        (selected == null || band.firstLevel > selected.firstLevel)) selected = band;
            if (selected != null)
            {
                var c = selected.config;
                return new GenerationConfig {
                    levelId=level, seed=c.seed, width=c.width,height=c.height,arrowCount=c.arrowCount,minLength=c.minLength,
                    maxLength=c.maxLength,maxBends=c.maxBends,density=c.density,minDependencyDepth=c.minDependencyDepth,
                    maxInitialMoves=c.maxInitialMoves,obstacleCount=c.obstacleCount,specialProbability=c.specialProbability,
                    targetDifficulty=c.targetDifficulty,maxAttempts=c.maxAttempts,maxSolverStates=c.maxSolverStates,
                    allowTwins=c.allowTwins,allowLocks=c.allowLocks,allowRotation=c.allowRotation,allowWormholes=c.allowWormholes,
                    allowOrbit=c.allowOrbit,allowFragile=c.allowFragile,allowConstellation=c.allowConstellation,allowGravity=c.allowGravity,
                    fill=c.fill,shape=c.shape
                };
            }
            if (level <= 5) return new GenerationConfig { levelId=level,width=5,height=6,arrowCount=3+level/2,maxLength=3,maxBends=1,density=.4f,targetDifficulty=15+level };
            // One smooth curve: the board grows, the arrow count climbs and the dependency chains get deeper with every level.
            int side=Math.Min(12,6+level/15);
            int rows=Math.Min(14,side+1+(level>=60?1:0));
            return new GenerationConfig { levelId=level,width=side,height=rows,
                arrowCount=Math.Min(36,(int)Math.Round(6+level*.22)),
                minLength=2,maxLength=Math.Min(8,4+level/20),maxBends=Math.Min(4,1+level/12),
                fill=.86f,targetDifficulty=Math.Min(85,18+level*.55f),
                minDependencyDepth=Math.Min(8,2+level/16),maxInitialMoves=Math.Max(2,(int)Math.Round(Math.Min(36,6+level*.22)*.3)),
                maxAttempts=14,maxSolverStates=20000,
                obstacleCount=level>100?2:(level>50?1:0), specialProbability=level>50?.5f:0f,
                allowTwins=level>=61,allowRotation=level>=51,allowLocks=level>=56,allowWormholes=level>=71,
                allowOrbit=level>=81,allowFragile=level>=76,allowConstellation=level>=91,allowGravity=level>=96 };
        }

        public static LevelData Campaign(int level, int campaignSeed = 271828)
        {
            level=Math.Max(1,level);
            if (level <= 5) return Tutorial(level, unchecked(campaignSeed*397^level));
            var config=ConfigForLevel(level);
            config.seed=unchecked(campaignSeed*397^level);
            return Generate(config);
        }
        public static LevelData Daily(DateTime date)
        {
            var config=ConfigForLevel(35);
            config.levelId=0; config.seed=date.Year*10000+date.Month*100+date.Day;
            return Generate(config);
        }

        public static LevelData Generate(GenerationConfig config, CancellationToken cancellationToken = default)
        {
            if (config == null) throw new ArgumentNullException(nameof(config));
            cancellationToken.ThrowIfCancellationRequested();
            var random = new RandomSource(config.seed);
            LevelData best = null;
            float bestScore = float.MaxValue;
            for (int attempt=0; attempt<Math.Max(1,Math.Min(30,config.maxAttempts)); attempt++)
            {
                cancellationToken.ThrowIfCancellationRequested();
                var level=Construct(config,random,cancellationToken);
                if (level.arrows.Count < 2) continue;
                var board=new BoardState(level);
                bool witnessValid = true;
                for (int i=level.arrows.Count-1;i>=0;i--)
                {
                    int id=level.arrows[i].id;
                    if (!board.TryMove(id,false).Success) { witnessValid=false; break; }
                    level.solution.Add(id);
                }
                if (!witnessValid || !board.IsComplete) continue;
                if (random.Unit() < config.specialProbability)
                    AddSpecial(level,config,random,cancellationToken);
                level.difficulty=DifficultyEvaluator.Evaluate(level,out int initial,out int depth);
                int count=0;
                foreach(var arrow in level.arrows) count+=arrow.cells.Count;
                if (initial>=level.arrows.Count && config.arrowCount>3) continue;
                float score=Math.Abs(level.difficulty-config.targetDifficulty)*.5f
                    + Math.Abs(config.arrowCount-level.arrows.Count)*12
                    + Math.Max(0,config.minDependencyDepth-depth)*8
                    + Math.Max(0,initial-config.maxInitialMoves)*9;
                if (score<bestScore) { bestScore=score; best=level; }
                if (score<6f) break;
            }
            if(best!=null) return best;
            var fallback=Tutorial(1+(int)((uint)config.seed%5),config.seed,config.levelId);
            fallback.usedFallback=true;
            return fallback;
        }

        private static LevelData Construct(GenerationConfig config, RandomSource random, CancellationToken token)
        {
            var level=new LevelData {width=Math.Max(3,Math.Min(20,config.width)),height=Math.Max(3,Math.Min(24,config.height)),
                seed=config.seed,levelId=config.levelId,generatorVersion=Version};
            var occupied=new HashSet<Cell>();
            int minLength=Math.Max(1,config.minLength);
            // Pack the arrows into a silhouette; fall back to the whole board when the shape is too small to hold them.
            int shape=config.shape>=0?config.shape%ShapeMasks.Count:PickShape(config,random);
            var mask=ShapeMasks.Build(shape,level.width,level.height);
            var cells=MaskCells(mask,level);
            if(cells.Count<Math.Max(6,config.arrowCount*minLength)) { mask=null; cells=MaskCells(null,level); }
            int area=cells.Count;
            int count=Math.Max(2,Math.Min(area/Math.Max(2,minLength),config.arrowCount));
            int maxLength=Math.Max(minLength,Math.Min(area,config.maxLength));
            int targetLength=Math.Max(minLength,Math.Min(maxLength,(int)Math.Round(area*config.fill/count)));
            for(int i=0;i<Math.Min(config.obstacleCount,area/8);i++)
            {
                var cell=cells[random.Next(cells.Count)];
                if(occupied.Add(cell)) level.tiles.Add(new TileData {cell=cell,type=TileType.Obstacle});
            }
            bool InMask(Cell c) => level.Contains(c) && (mask==null || mask[c.x,c.y]);
            int FreeNeighbours(Cell c,List<Cell> path)
            {
                int n=0;
                for(int d=0;d<4;d++)
                {
                    var next=c+((Direction)d).Vector();
                    if(InMask(next)&&!occupied.Contains(next)&&!path.Contains(next)) n++;
                }
                return n;
            }
            int failures=0;
            while(level.arrows.Count<count && failures<400)
            {
                token.ThrowIfCancellationRequested();
                var head=cells[random.Next(cells.Count)];
                if(occupied.Contains(head)) { failures++; continue; }
                // Aim at the longest open lane: longer lanes are the ones later arrows will cross, which creates the dependencies.
                Direction direction=Direction.Up;
                bool clear=false;
                int start=random.Next(4), bestLane=-1;
                for(int k=0;k<4;k++)
                {
                    var candidate=(Direction)((start+k)%4);
                    if(!ClearRay(level,occupied,head,candidate)) continue;
                    int lane=0;
                    for(var c=head+candidate.Vector();level.Contains(c);c+=candidate.Vector()) lane++;
                    if(!clear || lane>bestLane+(random.Unit()<.3f?-2:0)) { direction=candidate; bestLane=lane; }
                    clear=true;
                }
                if(!clear) { failures++; continue; }
                // Re-aim every arrow at what is still empty, so short arrows early on are made up for by longer ones later.
                int remainingCells=area-occupied.Count;
                int remainingArrows=Math.Max(1,count-level.arrows.Count);
                targetLength=Math.Max(minLength,(int)Math.Ceiling(remainingCells*config.fill/remainingArrows));
                int length=Math.Max(minLength,Math.Min(maxLength+3,targetLength+random.Next(2)));
                var path=new List<Cell>{head};
                var cell=head;
                Direction backwards=(Direction)(((int)direction+2)%4);
                int bends=0;
                while(path.Count<length)
                {
                    // Mostly hug the tightest free spot so no one-cell holes are left behind; sometimes wander for variety.
                    bool greedy=random.Unit()<.62f;
                    int offset=random.Next(4), bestFree=int.MaxValue;
                    Direction chosen=backwards;
                    bool placed=false;
                    for(int k=0;k<4;k++)
                    {
                        var nextDirection=(Direction)((offset+k)%4);
                        if(path.Count==1 && nextDirection!=backwards) continue;
                        int nextBends=bends+(nextDirection==backwards?0:1);
                        if(nextBends>Math.Max(0,config.maxBends)) continue;
                        var next=cell+nextDirection.Vector();
                        if(!InMask(next)||occupied.Contains(next)||path.Contains(next)) continue;
                        // Avoid tracing across the arrow's future exit ray.
                        if (OnRay(next,head,direction)) continue;
                        int free=FreeNeighbours(next,path);
                        if(!placed || (greedy && free<bestFree)) { chosen=nextDirection; bestFree=free; }
                        placed=true;
                        if(!greedy) break;
                    }
                    if(!placed) break;
                    int chosenBends=bends+(chosen==backwards?0:1);
                    cell+=chosen.Vector();
                    path.Add(cell);backwards=chosen;bends=chosenBends;
                }
                if(path.Count<minLength) { failures++; continue; }
                path.Reverse();
                var arrow=new ArrowData{id=level.arrows.Count+1,direction=direction,cells=path,colorIndex=random.Next(5)};
                level.arrows.Add(arrow);
                foreach(var point in path) occupied.Add(point);
                failures=0;
            }
            return level;
        }

        private static List<Cell> MaskCells(bool[,] mask,LevelData level)
        {
            var list=new List<Cell>();
            for(int y=0;y<level.height;y++) for(int x=0;x<level.width;x++)
                if(mask==null||mask[x,y]) list.Add(new Cell(x,y));
            return list;
        }

        private static int PickShape(GenerationConfig config,RandomSource random)
        {
            // Small, early boards only get bold silhouettes; the full gallery opens up as the boards grow.
            if(config.width<=6||config.levelId<=14) return ShapeMasks.Simple[random.Next(ShapeMasks.Simple.Length)];
            return random.Next(ShapeMasks.Count);
        }

        private static bool ClearRay(LevelData level, HashSet<Cell> occupied, Cell head, Direction dir)
        {
            for(var cell=head+dir.Vector();level.Contains(cell);cell+=dir.Vector())
                if(occupied.Contains(cell)) return false;
            return true;
        }
        private static bool OnRay(Cell cell,Cell head,Direction direction)
        {
            Cell vector=direction.Vector(), delta=cell-head;
            return delta.x*vector.y==delta.y*vector.x && delta.x*vector.x+delta.y*vector.y>0;
        }
        private static Cell RandomCell(LevelData level, RandomSource random) => new Cell(random.Next(level.width),random.Next(level.height));

        private static void AddSpecial(LevelData level, GenerationConfig config, RandomSource random, CancellationToken token)
        {
            var kinds=new List<int>();
            if(config.allowLocks) kinds.Add(0);
            if(config.allowTwins) kinds.Add(1);
            if(config.allowConstellation) kinds.Add(2);
            if(config.allowRotation) kinds.Add(3);
            if(config.allowWormholes) kinds.Add(4);
            if(config.allowOrbit) kinds.Add(5);
            if(config.allowFragile) kinds.Add(6);
            if(config.allowGravity) kinds.Add(7);
            if(kinds.Count==0) return;
            int kind=kinds[random.Next(kinds.Count)];
            ArrowData a=level.arrows.Find(x=>x.id==level.solution[0]);
            ArrowData b=level.arrows.Find(x=>x.id==level.solution[level.solution.Count-1]);
            var free=new List<Cell>();
            var occupied=new HashSet<Cell>();
            foreach(var arrow in level.arrows) foreach(var cell in arrow.cells) occupied.Add(cell);
            foreach(var tile in level.tiles) occupied.Add(tile.cell);
            for(int y=0;y<level.height;y++) for(int x=0;x<level.width;x++)
            { var cell=new Cell(x,y); if(!occupied.Contains(cell)) free.Add(cell); }
            int originalTiles=level.tiles.Count;
            if(kind==0) b.keyId=a.id;
            else if(kind==1) { a.twinId=b.id;b.twinId=a.id; }
            else if(kind==2) { level.constellationChain.Add(a.id);level.constellationChain.Add(b.id); }
            else
            {
                if(free.Count<2) return;
                var cell=free[random.Next(free.Count)];
                // Prefer a tile on a used escape route so it changes the puzzle.
                var routeCells=new List<Cell>();
                var board=new BoardState(level);
                foreach(int id in level.solution)
                {
                    var result=board.TryMove(id);
                    foreach(var route in result.Routes)
                        foreach(var point in route.HeadPath)
                            if(free.Contains(point)) routeCells.Add(point);
                }
                if(routeCells.Count>0) cell=routeCells[random.Next(routeCells.Count)];
                Cell other=free[(free.IndexOf(cell)+1+random.Next(free.Count-1))%free.Count];
                var tile=new TileData {cell=cell};
                switch(kind)
                {
                    case 3: tile.type=random.Next(2)==0?TileType.RotationClockwise:TileType.RotationCounterclockwise;break;
                    case 4: tile.type=TileType.Wormhole;tile.destination=other;
                        level.tiles.Add(new TileData {cell=other,type=TileType.Wormhole,destination=cell});break;
                    case 5: tile.type=TileType.Orbit;tile.orbit.Add(cell);tile.orbit.Add(other);break;
                    case 6: tile.type=TileType.Fragile;tile.triggerId=a.id;break;
                    case 7: tile.type=TileType.Gravity;tile.direction=(Direction)random.Next(4);break;
                }
                level.tiles.Add(tile);
            }
            var solved=PuzzleSolver.Solve(new BoardState(level),token,config.maxSolverStates);
            if(solved.Solved) { level.solution=solved.Moves;return; }
            a.twinId=b.twinId=b.keyId=0; level.constellationChain.Clear();
            level.tiles.RemoveRange(originalTiles,level.tiles.Count-originalTiles);
        }

        private static LevelData Tutorial(int levelNumber,int seed,int levelId=-1)
        {
            var level=new LevelData {levelId=levelId<0?levelNumber:levelId,seed=seed,width=5,height=6,generatorVersion=Version};
            switch(levelNumber)
            {
                case 1:
                    Add(level,Direction.Right,new Cell(0,3),new Cell(1,3),new Cell(2,3));
                    Add(level,Direction.Up,new Cell(4,2),new Cell(4,3),new Cell(4,4));
                    Add(level,Direction.Left,new Cell(3,1),new Cell(3,2),new Cell(2,2));
                    break;
                case 2:
                    Add(level,Direction.Right,new Cell(0,1),new Cell(1,1),new Cell(2,1));
                    Add(level,Direction.Up,new Cell(3,0),new Cell(3,1),new Cell(3,2));
                    Add(level,Direction.Right,new Cell(1,4),new Cell(2,4),new Cell(3,4));
                    Add(level,Direction.Left,new Cell(1,3),new Cell(0,3));
                    break;
                case 3:
                    Add(level,Direction.Up,new Cell(1,0),new Cell(1,1),new Cell(1,2));
                    Add(level,Direction.Right,new Cell(0,3),new Cell(1,3),new Cell(2,3));
                    Add(level,Direction.Down,new Cell(4,5),new Cell(4,4),new Cell(4,3));
                    Add(level,Direction.Down,new Cell(3,1),new Cell(4,1),new Cell(4,0));
                    Add(level,Direction.Left,new Cell(3,5),new Cell(2,5),new Cell(1,5));
                    break;
                case 4:
                    Add(level,Direction.Right,new Cell(0,0),new Cell(0,1),new Cell(1,1),new Cell(2,1));
                    Add(level,Direction.Up,new Cell(3,0),new Cell(4,0),new Cell(4,1),new Cell(4,2));
                    Add(level,Direction.Left,new Cell(4,4),new Cell(4,3),new Cell(3,3),new Cell(2,3));
                    Add(level,Direction.Up,new Cell(0,2),new Cell(0,3),new Cell(0,4));
                    Add(level,Direction.Right,new Cell(2,5),new Cell(3,5),new Cell(4,5));
                    Add(level,Direction.Up,new Cell(2,4),new Cell(1,4),new Cell(1,5));
                    break;
                default:
                    Add(level,Direction.Right,new Cell(0,2),new Cell(1,2),new Cell(1,3),new Cell(2,3));
                    Add(level,Direction.Down,new Cell(4,5),new Cell(4,4),new Cell(4,3));
                    Add(level,Direction.Left,new Cell(4,1),new Cell(3,1),new Cell(2,1));
                    Add(level,Direction.Down,new Cell(0,1),new Cell(0,0));
                    Add(level,Direction.Right,new Cell(1,5),new Cell(2,5),new Cell(3,5));
                    Add(level,Direction.Down,new Cell(2,4),new Cell(3,4),new Cell(3,3),new Cell(3,2));
                    break;
            }
            level.solution=PuzzleSolver.Solve(new BoardState(level)).Moves;
            level.difficulty=DifficultyEvaluator.Evaluate(level);
            return level;
        }
        private static void Add(LevelData level,Direction direction,params Cell[] cells)
        {
            level.arrows.Add(new ArrowData {id=level.arrows.Count+1,colorIndex=level.arrows.Count%5,direction=direction,cells=new List<Cell>(cells)});
        }
    }
}







