using System;
using System.Collections.Generic;
using System.Threading;
using NUnit.Framework;

namespace Celestial.Tests
{
    public sealed class CoreTests
    {
        private static ArrowData Arrow(int id, Direction direction, params Cell[] path)
        {
            return new ArrowData { id=id, direction=direction, cells=new List<Cell>(path) };
        }
        private static LevelData Level(params ArrowData[] arrows)
        {
            return new LevelData {width=5,height=5,arrows=new List<ArrowData>(arrows)};
        }
        private static Cell C(int x,int y) => new Cell(x,y);

        [Test]
        public void BlockedMoveIsAtomicAndUndoRestoresProgress()
        {
            var level=Level(Arrow(1,Direction.Right,C(0,2),C(1,2)),Arrow(2,Direction.Up,C(3,2),C(3,3)));
            var board=new BoardState(level);
            Assert.That(board.Preview(1).BlockerId,Is.EqualTo(2));
            Assert.False(board.TryMove(1).Success);
            Assert.That(board.Turn,Is.Zero);
            Assert.That(board.Hint(),Is.EqualTo(2));
            Assert.True(board.TryMove(2).Success);
            Assert.True(board.TryMove(1).Success);
            Assert.True(board.IsComplete);
            Assert.True(board.Undo());
            Assert.True(board.IsActive(1));
            board.Restart();
            Assert.That(board.RemainingCount,Is.EqualTo(2));
        }

        [Test]
        public void SelfCollisionAndIllegalOverlapAreDetected()
        {
            var arrow=Arrow(1,Direction.Right,C(3,3),C(3,2),C(3,1),C(2,1),C(1,1),C(1,2),C(2,2));
            var level=Level(arrow);
            Assert.That(new BoardState(level).Preview(1).BlockerId,Is.EqualTo(1));
            Assert.That(LevelValidator.Validate(level),Is.Not.Empty);
            level.arrows.Add(Arrow(2,Direction.Up,C(2,2)));
            Assert.That(LevelValidator.ValidateGeometry(level),Is.Not.Empty);
        }

        [Test]
        public void TwinsReleaseAtomicallyAndLocksRequireTheirKey()
        {
            var a=Arrow(1,Direction.Left,C(1,1),C(0,1));
            var b=Arrow(2,Direction.Right,C(3,2),C(4,2));
            var key=Arrow(3,Direction.Up,C(2,3),C(2,4));
            a.twinId=2;b.twinId=1;a.keyId=3;
            var board=new BoardState(Level(a,b,key));
            Assert.False(board.TryMove(2).Success);
            Assert.True(board.TryMove(3).Success);
            var move=board.TryMove(2);
            Assert.That(move.Routes.Count,Is.EqualTo(2));
            Assert.True(board.IsComplete);
            board.Undo();
            Assert.True(board.IsActive(1));
            Assert.True(board.IsActive(2));
        }

        [Test]
        public void RotationAndGravityRedirectRoute()
        {
            var level=Level(Arrow(1,Direction.Right,C(0,2),C(1,2)));
            level.tiles.Add(new TileData{cell=C(2,2),type=TileType.RotationClockwise});
            level.tiles.Add(new TileData{cell=C(2,1),type=TileType.Gravity,direction=Direction.Right});
            var route=new BoardState(level).Preview(1).Routes[0];
            CollectionAssert.AreEqual(new[]{C(1,2),C(2,2),C(2,1),C(3,1),C(4,1),C(5,1),C(6,1)},route.HeadPath);
        }

        [Test]
        public void WormholeTraceMarksJumpAndChecksDestination()
        {
            var level=Level(Arrow(1,Direction.Right,C(0,1),C(1,1)));
            level.tiles.Add(new TileData{cell=C(2,1),type=TileType.Wormhole,destination=C(3,4)});
            level.tiles.Add(new TileData{cell=C(3,4),type=TileType.Wormhole,destination=C(2,1)});
            Assert.That(LevelValidator.Validate(level),Is.Empty);
            var result=new BoardState(level).Preview(1);
            Assert.True(result.Success);
            Assert.That(result.Routes[0].PortalSteps,Is.EqualTo(new[]{2}));
            Assert.That(result.Routes[0].HeadPath[2],Is.EqualTo(C(3,4)));
        }

        [Test]
        public void OrbitFragileAndChainAreFullyRestoredOnUndo()
        {
            var level=Level(Arrow(1,Direction.Up,C(0,3),C(0,4)),Arrow(2,Direction.Right,C(1,1),C(2,1)));
            var fragile=new TileData{cell=C(3,1),type=TileType.Fragile,triggerId=1};
            var orbit=new TileData{cell=C(4,3),type=TileType.Orbit,orbit=new List<Cell>{C(4,3),C(3,3)}};
            level.tiles.Add(fragile);level.tiles.Add(orbit);
            level.constellationChain.AddRange(new[]{1,2});
            var board=new BoardState(level);
            Assert.False(board.Preview(2).Success);
            Assert.True(board.TryMove(1).Success);
            Assert.False(board.IsTileActive(fragile));
            Assert.That(board.GetTileCell(orbit),Is.EqualTo(C(3,3)));
            Assert.True(board.Preview(2).Success);
            board.Undo();
            Assert.True(board.IsTileActive(fragile));
            Assert.That(board.GetTileCell(orbit),Is.EqualTo(C(4,3)));
        }

        [Test]
        public void DynamicSolverLooksAheadAndRestoresBoard()
        {
            var level=Level(Arrow(1,Direction.Right,C(0,0),C(1,0)),Arrow(2,Direction.Right,C(0,2),C(1,2)));
            level.tiles.Add(new TileData{cell=C(4,4),type=TileType.Orbit,orbit=new List<Cell>{C(4,4),C(3,2)}});
            var board=new BoardState(level);
            Assert.True(board.Preview(1).Success);
            Assert.True(board.Preview(2).Success);
            var solve=PuzzleSolver.Solve(board);
            Assert.True(solve.Solved);
            Assert.That(solve.Moves[0],Is.EqualTo(2));
            Assert.That(board.Turn,Is.Zero);
            Assert.That(board.Hint(),Is.EqualTo(2));
        }

        [Test]
        public void GeneratorIsDeterministicAndAllTutorialsAreValid()
        {
            for(int i=1;i<=5;i++) Assert.That(LevelValidator.Validate(LevelGenerator.Campaign(i)),Is.Empty);
            var config=LevelGenerator.ConfigForLevel(85);
            config.seed=12345;
            var a=LevelGenerator.Generate(config);
            var b=LevelGenerator.Generate(config);
            Assert.That(a.solution,Is.EqualTo(b.solution));
            Assert.That(a.difficulty,Is.EqualTo(b.difficulty));
            Assert.That(a.arrows.Count,Is.EqualTo(b.arrows.Count));
            for(int i=0;i<a.arrows.Count;i++)
                Assert.That(a.arrows[i].cells,Is.EqualTo(b.arrows[i].cells));
            Assert.That(LevelValidator.Validate(a),Is.Empty);
            using(var source=new CancellationTokenSource())
            {
                source.Cancel();
                Assert.Throws<OperationCanceledException>(()=>LevelGenerator.Generate(config,source.Token));
            }
        }
    }
}

