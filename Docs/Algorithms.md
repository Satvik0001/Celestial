# Puzzle algorithms

## Representation and movement

LevelData is a serializable description, independent of Unity and the current turn. Arrow cells are ordered from tail to head; a direction must agree with the final segment of any multi-cell arrow. BoardState owns removed IDs, orbit indices, selected move history and a private undo stack. Replay the selected IDs to restore state, including linked releases and orbit stalls.

Every move is simulated on reusable flat arrays indexed by y * width + x. Each moving arrow has a body queue. Each tick vacates its tail, evaluates the new head cell, then enqueues the head. The remaining body blocks self-crossings; stepping through a vacated tail is legal. All twin tails vacate together, then both heads advance on the same tick; collisions between heads, including simultaneous swaps, invalidate the linked move. A blocked preview leaves logical state untouched. A successful trace includes the initial head cell, every subsequent head position and enough outside cells to remove the complete body. Portal steps identify discontinuities in that trace.

Rotation stars turn any entering arrow clockwise or counterclockwise by 90 degrees. Gravity cells direct any entering arrow in their indicated cardinal direction; adjacent gravity cells form a region. Paired wormholes move the head to the reciprocal partner on its next simulation tick, retaining direction. The body follows through both positions. Arrival at the partner does not immediately teleport back. Repeated in-board head/direction/portal states invalidate cycles.

Lock arrows become available when their referenced key has escaped. A twin pair must satisfy both locks and both paths. Fragile stars occupy a grid cell until the configured trigger arrow escapes. A constellation sequence requires its arrows to escape in order; its active flags can drive incremental star reveal. Orbit obstacles advance one track position after each successful release transaction. If the next cell is occupied by a still-active arrow, the orbit stalls for that turn. Each track has distinct positions and may cross an initially occupied arrow cell, but cannot intersect any other tile or orbit track.

## Validation and solving

Geometry validation checks positive unique IDs, bounds, contiguous paths, direction, occupancy, reciprocal twins, reciprocal wormholes, valid triggers/keys, distinct sequence IDs and orbit tracks. The same gameplay simulator validates every stored solution. A static board has monotone removal: after an available release, obstacles and dependencies can only disappear. The standard solver repeatedly executes an available move, records its ID and restores the starting board before returning. This is an iterative dependency elimination procedure. Orbiting obstacles break monotonicity, so the dynamic solver performs bounded depth-first search over available moves, memoizing failed states by active-arrow flags and orbit positions. The default visited-state cap is 10,000. Cancellation is checked before search and each iteration or recursive state. Hint picks the first move from a complete solution to the current state; zero indicates no solution within the configured limits.

Let N be the number of arrows, G the board area, L the total occupied arrow cells, P the length of a head trace, B the longest arrow, and T the number of special tiles. A preview costs O(G + L + T + PB) time (body exit check scans at most B cells per step) and O(G + P + B) working space including the trace. Redirect loop detection bounds the in-board part of a route by the finite head/direction/portal state space. At most two moving arrows share a tick. The stationary solver costs O(N²) previews in the worst case, and stores O(N + G) persistent state plus transient routes. Dynamic search can explore exponentially many orderings but is limited by its state cap; memoization stores O(cap * (N + T)) state-key characters. Undo stores removed IDs and a copy of orbit indices for each move, O(NT) over a full level.

## Generation and difficulty

A versioned xorshift32 stream supplies framework-independent random integers from a seed. Reverse construction chooses a head with a clear straight exit, grows a unique contiguous path backwards from it, caps bends and keeps the whole body clear of existing arrows, obstacles and its own exit ray. Newly placed arrows may obstruct previous arrows. The reverse insertion sequence is replayed through TryMove before the candidate is accepted. A bounded mechanic mutation proposes one of the enabled special mechanics and retains it only after a successful full solve. Invalid changes are rolled back. This makes advanced layouts mechanic-aware and supports predictable local replay even when orbit positions depend on move order.

Candidates with fewer than two arrows and trivially all-available initial layouts for normal-sized puzzles are discarded. A deterministic score compares measured difficulty, target density, arrow count, initial choices and dependency-chain depth. It selects the closest valid candidate within the configured attempts. Bounds or unsuitable constraints may prevent an exact arrow count, density or dependency target; valid nearby candidates are preferred. When no suitable candidate exists, the seed selects from five known-valid tutorial layouts and sets usedFallback. The generator caps board dimensions to 20x24, construction stalls to 180 consecutive attempts and candidate attempts to 30. Complexity is bounded by these configurable attempts, random path construction, validation replay and solver calls. Core generation and solver code are free of Unity API calls for worker thread use.

Difficulty is scored on a 0–100 scale using arrow count, average length, bends, density, blocked-choice ratio throughout a solution, dependency depth, tiles, linked/locked arrows and constellation chains. It is a heuristic, subject to playtesting. Tutorial levels 1–5 are manually arranged with different dependency patterns. Levels 6–20 use 6x7 boards with 6–9 short arrows, 21–50 use 7x8 with 11–13 arrows, and later levels alternate larger boards with a shorter board every fifth level. Beyond 100, board dimensions and longer route lengths rotate among three configurations. Mechanic eligibility is staged: clockwise/counterclockwise rotation at 51, locks at 56, twins at 61, wormholes at 71, fragile stars at 76, orbit at 81, constellation at 91 and gravity at 96. A configurable ProgressionBand list can override the default thresholds and parameters.

Defaults: width 7, height 8, 9 arrows, lengths 2–5, at most 3 bends, target occupancy .56, dependency depth 2, maximum initial moves 5, target difficulty 30, no obstacles or specials, 6 candidate attempts, 10,000 solver states. All special toggles default true when configured probability is nonzero. Campaign seed is 271828 by default mixed with the level index; daily seed uses calendar YYYYMMDD. A fixed seed and configuration are reproducible with generator version 1.

## Desktop benchmark

Run `dotnet run --project Tools/Benchmark/Benchmark.csproj -c Release -- 3000` from the project root. Measured with .NET 10.0.405 on the development Windows workstation, 3,000 seeds across campaign bands 6–130.

| Measurement | Result |
|---|---:|
| Solvable and geometry valid | 3,000/3,000 (100%) |
| Stored solutions replayed successfully | 3,000/3,000 |
| Fallbacks | 0 |
| Below target arrow count | 17/3,000 (0.57%) |
| Average generation time | 2.201 ms |
| Average independent solver time | 0.054 ms |
| Average allocated bytes per generation (thread cumulative) | 2,470,294 bytes |
| Total elapsed | 6.90 seconds |

Difficulty count by interval: 0–9: 0, 10–19: 0, 20–29: 16, 30–39: 274, 40–49: 727, 50–59: 810, 60–69: 1138, 70–79: 35, 80–89: 0, 90–100: 0.

Generated puzzles included 258 twins, 257 locks, 86 constellation chains, 1,920 standard obstacles, 173 clockwise rotations, 171 counterclockwise rotations, 118 wormholes, 131 orbit obstacles, 177 fragile stars and 49 gravity zones. Counts represent puzzles containing each mechanic.

These timings measure desktop core computation and thread allocations, not mobile frame time, device memory or perceived difficulty. Unity EditMode tests cover movement, blocked and self-crossing arrows, undo, twin/lock release, redirects, portals, orbit/fragile/constellation behavior, dynamic hint lookahead, determinism and cancellation. Device performance and playtesting require mobile validation.
