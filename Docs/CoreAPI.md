# Core API

Namespace `Celestial`. Serialized fields use camelCase. Runtime properties/methods use PascalCase. Cells use x right, y up. IDs are positive and 0 means absent. `cells` is tail to head.

- Cell(int x,int y), x, y, equality and +/- operators.
- Direction: Up, Right, Down, Left. Direction.Vector().
- ArrowData: id, colorIndex, twinId, keyId, cells, direction; Head property.
- TileData: cell, destination, type, direction, triggerId, orbit.
- TileType: Obstacle, RotationClockwise, RotationCounterclockwise, Wormhole, Orbit, Fragile, Gravity.
- LevelData: width, height, seed, generatorVersion, levelId, arrows, tiles, solution, constellationChain, difficulty; Contains(Cell).
- BoardState(LevelData): Level, RemainingCount, Turn, IsComplete, MoveHistory, IsActive(int), IsTileActive(TileData), GetTileCell(TileData), Preview(int), TryMove(int), Undo(), Restart(), Hint(CancellationToken=default).
- MoveResult: Success, Reason, BlockerId (0 for tile), BlockedAt (nullable Cell), Routes.
- ArrowRoute: ArrowId, HeadPath (includes starting head and subsequent steps until tail leaves), PortalSteps (zero-based indices in HeadPath, jumping to destination on specified step).
- LevelGenerator.Generate(GenerationConfig, CancellationToken=default), Campaign(int, int campaignSeed=271828), Daily(DateTime), ConfigForLevel(int, List<ProgressionBand> bands=null).
- GenerationConfig: width, height, arrowCount, minLength, maxLength, maxBends, density, minDependencyDepth, maxInitialMoves, obstacleCount, specialProbability, targetDifficulty, seed, levelId, maxAttempts, maxSolverStates, allowTwins, allowLocks, allowRotation, allowWormholes, allowOrbit, allowFragile, allowConstellation, allowGravity.
- ProgressionBand: firstLevel, config. Lists of bands may be supplied to ConfigForLevel. Latest eligible threshold wins.
- LevelValidator.Validate(LevelData) and ValidateGeometry(LevelData) return lists of error messages.
- PuzzleSolver.Solve(BoardState, CancellationToken=default, int maxStates=10000) returns SolveResult with Solved, Moves, StatesVisited, LimitReached. It restores the board before returning.
- DifficultyEvaluator.Evaluate(LevelData) returns 0–100 float.
- LevelData.usedFallback indicates fallback selection; LevelGenerator.Version is the generator version.
