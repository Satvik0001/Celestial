using System;
using System.Diagnostics;
using Celestial;

class Program
{
    static void Main(string[] args)
    {
        for(int levelId=1;levelId<=5;levelId++)
        {
            var tutorial=LevelGenerator.Campaign(levelId);
            var errors=LevelValidator.Validate(tutorial);
            Console.WriteLine($"Tutorial {levelId}: {string.Join("; ",errors)} Solution {string.Join(",",tutorial.solution)}");
            if(errors.Count>0) throw new Exception("Invalid tutorial");
        }
        int count=args.Length>0?int.Parse(args[0]):2000;
        var total=Stopwatch.StartNew();
        var timer=new Stopwatch();
        double generation=0,solving=0;
        long allocated=0;
        int valid=0,shortCount=0,fallbacks=0,twins=0,locks=0,chains=0;
        int[] tiles=new int[Enum.GetValues(typeof(TileType)).Length];
        int[] distribution=new int[10];
        for(int i=0;i<count;i++)
        {
            int levelId=6+i%125;
            var config=LevelGenerator.ConfigForLevel(levelId);
            config.seed=i*7919;
            long before=GC.GetAllocatedBytesForCurrentThread();
            timer.Restart();
            var level=LevelGenerator.Generate(config);
            generation+=timer.Elapsed.TotalMilliseconds;
            allocated+=GC.GetAllocatedBytesForCurrentThread()-before;
            timer.Restart();
            var solution=PuzzleSolver.Solve(new BoardState(level));
            solving+=timer.Elapsed.TotalMilliseconds;
            if(solution.Solved && LevelValidator.ValidateGeometry(level).Count==0)
            {
                var board=new BoardState(level);
                foreach(int id in level.solution)
                    if(!board.TryMove(id).Success) throw new Exception($"Invalid stored solution for {i}");
                if(!board.IsComplete) throw new Exception($"Incomplete solution for {i}");
                valid++;
            }
            if(level.arrows.Count<config.arrowCount) shortCount++;
            if(level.usedFallback) fallbacks++;
            if(level.arrows.Exists(a=>a.twinId!=0)) twins++;
            if(level.arrows.Exists(a=>a.keyId!=0)) locks++;
            if(level.constellationChain.Count>0) chains++;
            foreach(var type in Enum.GetValues(typeof(TileType)))
                if(level.tiles.Exists(t=>t.type==(TileType)type)) tiles[(int)type]++;
            distribution[Math.Min(9,(int)level.difficulty/10)]++;
            if((i+1)%500==0) Console.WriteLine($"Processed {i+1}");
        }
        Console.WriteLine($"Seeds {count}, valid {valid}, under-target arrows {shortCount}, elapsed {total.Elapsed.TotalSeconds:F2}s");
        Console.WriteLine($"Mean generation {generation/count:F3} ms, mean solving {solving/count:F3} ms, mean generation allocated {allocated/count:N0} bytes");
        Console.WriteLine($"Fallbacks {fallbacks}, twin puzzles {twins}, lock puzzles {locks}, constellation puzzles {chains}");
        Console.WriteLine("Puzzle counts by tile enum: "+string.Join(", ",tiles));
        Console.WriteLine("Difficulty histogram (0-9 to 90+): "+string.Join(", ",distribution));
        if(valid!=count) Environment.ExitCode=1;
    }
}


