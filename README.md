<div align="center">
  <img src="Assets/Celestial/Resources/Sky/Icon.png" alt="Celestial App Icon" width="136" />
  <h1>Celestial</h1>
  <p><strong>A relaxing, astronomy-inspired portrait arrow puzzle game built with Unity</strong></p>
  <p>
    Procedural solver-verified puzzles · 88 J2000 Constellations · Interactive ray-traced planet shader · Synthesized soundtrack &amp; native haptics · 100% Offline
  </p>
  <p>
    <img src="https://img.shields.io/badge/Unity-6000.4.6f1-222C37?logo=unity&logoColor=white" alt="Unity 6000.4.6f1" />
    <img src="https://img.shields.io/badge/C%23-.NET-512BD4?logo=dotnet&logoColor=white" alt="C#" />
    <img src="https://img.shields.io/badge/Render%20Pipeline-URP%2017.4.0%20(2D)-3B4261" alt="URP 17.4.0" />
    <img src="https://img.shields.io/badge/Platforms-Android%20%7C%20iOS%20%7C%20Windows-4A5568" alt="Platforms" />
    <img src="https://img.shields.io/badge/Stage-Pre--Release%20QA-6B5B95" alt="Pre-Release QA" />
  </p>
</div>

---

## Game Overview

**Celestial** is an offline, portrait-oriented logic puzzle game inspired by stargazing and quiet night skies. Each board arranges intertwined, multi-segment arrows into geometric silhouettes suspended above serene astronomical landscapes. Tapping any arrow with an unobstructed route sends it gliding along its path and out past the board perimeter—where it collapses into a drifting four-pointed star.

Clearing puzzles illuminates stars inside an **88-constellation Star Atlas** built from real J2000 astronomical coordinates, gradually unlocking twelve painted sky themes and rotating celestial worlds. Celestial is designed as a calm, unhurried single-player experience with no timers, no ads, no analytics, and zero network permissions.

---

## Gameplay

### Core Puzzle Rules
- **Tap to Release**: Tap or click anywhere along an arrow's body. If its head can trace an unobstructed path to exit the board, the entire tail follows along every bend and transforms into a shooting star.
- **Dependency Ordering**: Arrows block one another's lanes. Players analyze crossing paths and special modifiers to release outer dependencies first and unravel the board.
- **Tutorials & Assistance**:
  - **Levels 1–5** serve as an interactive tutorial with unlimited tries and free **Undo** / **Hint** actions.
  - From **Level 6 onward** (as well as Daily and Endless modes), each run starts with **3 Hearts**. Tapping a blocked arrow shakes it in recoil, highlights the blocking element, and deducts one heart.
  - **Stardust Economy**: Clearing puzzles awards **Stardust** (scaling with mode, arrow count, difficulty, and a +25% flawless bonus for zero hints/undos). Stardust can be spent on **Undo**, non-repeating **Hints**, or **Continue** (refilling 3 hearts while preserving board progress).

### Game Modes
- **Campaign**: Deterministic progressive journey (`SkyBook.campaignSeed`) introducing silhouette boards and staged mechanics. Every 5 new campaign clears completes a constellation chart and unlocks a new sky theme (through Chapter 9 / Level 45, with all 88 constellations collectible across 440 campaign levels and cycling thereafter). Includes a paginated **Levels** browser (20 levels per page) for replaying cleared boards.
- **Daily Puzzle**: A fresh puzzle seeded deterministically from the current UTC calendar date (`YYYYMMDD`), tracking unique daily clears.
- **Endless**: Continuously chains procedurally generated puzzles with a persistent rolling seed and smooth transitions.

### Staged Mechanics
As campaign levels progress, new interactions layer onto the grid:
- **Blocking Stars** *(Level 51+)* — Static circled stars that obstruct lanes.
- **Turn Stars** *(Level 51+)* — Clockwise and counterclockwise nodes that bend any passing arrow by 90°.
- **Locks & Keys** *(Level 56+)* — Locked arrows remain unavailable until their linked key arrow escapes.
- **Twin Arrows** *(Level 61+)* — Paired arrows evaluated and launched simultaneously on shared simulation ticks.
- **Portals / Wormholes** *(Level 71+)* — Reciprocal portal pairs teleport an arrow's head across the board while its body follows cleanly.
- **Split (Fragile) Stars** *(Level 76+)* — Obstacles tied to a trigger arrow that dissolve once that arrow leaves the board.
- **Moving (Orbit) Stars** *(Level 81+)* — Obstacles that step along a multi-cell orbital track after every valid move (stalling if the next cell is occupied and rewinding accurately on Undo).
- **Star Chains (Constellations)** *(Level 91+)* — Numbered dot sequences requiring marked arrows to escape in order, illuminating progressive constellation lines on the board.
- **Gravity Circles** *(Level 96+)* — Directional nodes that override an entering arrow's heading.

---

## Key Features

- **Deterministic Procedural Level Generation**: Seeded `xorshift32` generator creating silhouette-packed puzzles across 15 recognizable shapes with automated difficulty scoring and guaranteed valid fallbacks.
- **Solver-Verified Solvability & Lookahead Hints**: Static dependency elimination and bounded dynamic state-space search verify every generated puzzle and guarantee hints never strand an orbit-based board.
- **Concurrent Non-Blocking Arrow Flights**: Players can tap and release multiple unobstructed arrows concurrently without waiting for earlier animations to finish.
- **Celestial Particle & Star Effects**: Single-mesh procedural rendering for arrows, wakes, glowing hints, and pooled shooting-star particles with zero per-particle `GameObject` allocations.
- **Interactive Ray-Sphere Planet Shader**: Swipable 3D-lit planetary globe (`Celestial/Planet`) with exponential inertia decay, tilted icy orbital rings with depth occlusion, and seamless longitude wrap blending.
- **12 Astronomical Sky Themes**: Distinct horizon triptychs and planetary surface maps (*Twilight*, *Lunar Sea*, *Aurora*, *Nebula*, *Andromeda*, *Stardust*, *Emberfall*, *Jade Eclipse*, *Blue Hour*, *Rosewater*, *Sunstone*, *Sea Glass*), plus automatic chapter progression or manual pinning.
- **88-Constellation Star Atlas**: Stereographically projected J2000 star charts (`RA`, `Dec`, `HIP` identifiers, magnitude-scaled stars, 12 zodiac vector glyphs) browsable via Journey, Zodiac, or A–Z with card recycling.
- **Synthesized Soundtrack & Audio Rig**: Original 72-second 6/8 instrumental (*Paper Moons*) + 24-second shoreline ambience (*Halo*) + 8 procedural SFX cues generated via Node.js (`Tools/Compose.cjs`) and played across 3 pooled `AudioSource` voices.
- **Native Mobile Haptics**: Synchronized priority-queued tactile patterns with custom native bridges for iOS (`UIImpactFeedbackGenerator`) and Android (`VibrationEffect` waveforms / system tap fallback).
- **Comfort & Accessibility Options**: **Bedtime Mode** (warm dimmed arrow palette, reduced brightness/motion, optional quiet haptics), **Reduced Motion** support (disabling drift/inertia/travel while retaining direct planet drag), independent Music & SFX sliders, Vibration toggle, and hardware Back/Escape support.
- **Corruption-Resilient Local Persistence**: Alternating dual-slot JSON envelopes (`sky-0.json` / `sky-1.json`) verified by SHA-256 checksums, storing initial layouts and move histories to rebuild full Undo stacks across sessions.
- **Built-in Unity Authoring Tools**: Custom Editor windows for level creation (`Level Studio`), batch generation (`Generator Studio`), theme editing (`Theme Studio`), screen framing (`Page Gallery`), and player builds.

---

## Technical Highlights

Celestial is structured to demonstrate clean separation of concerns, deterministic simulation, custom procedural rendering, and mobile-conscious optimization in Unity.

### 1. Layered Assembly Architecture
Code under [`Assets/Celestial/Scripts`](Assets/Celestial/Scripts) is cleanly partitioned inside the `Celestial` namespace:
- **Core** (`LevelData`, `BoardState`, `PuzzleSolver`, `LevelGenerator`): Pure C# with **zero UnityEngine dependencies**. Because simulation, generation, and solving never touch Unity object lifetimes, frame timing, or `UnityEngine.Random`, levels generate asynchronously on worker threads (`LevelQueue` via `Task.Run` + `CancellationToken`) and execute directly inside the standalone .NET 10 CLI benchmark.
- **Board** (`BoardGraphic`, `SkyBackdrop`, `SkyGradient`, `StarAtlas`, `StarChart`): Custom `MaskableGraphic` mesh generators and stereographic projection math.
- **App** (`CelestialApp`, `PlaySession`, `Observatory`, `ProfileStore`, `Economy`, `LevelQueue`, `SkyBook`): State transitions, economy transactions, dual-slot persistence, and background puzzle prefetching.
- **UI** (`Panels`, `ScreenLayout`, `CelestialStage`, `MenuPages`, `PlayHud`, `AtlasPages`, `SettingsPages`, `PlanetView`, `Glyph`, `SoftButton`, `ButtonLight`, `PageSwipe`, `LandscapeTile`): Responsive portrait canvas management and custom UI geometry.
- **Feedback** (`Feedback`, `Haptics`, `TouchMotor`): Frame-coalesced audio and tactile cue scheduler with native iOS/Android bridges.
- **Editor** (`Celestial.Editor`): Custom authoring studios, texture postprocessor (`ArtImporter`), and manifest stripper (`OfflinePlayer`).

### 2. Puzzle Simulation & Solver Algorithms
- **Flat-Grid Tick Simulator (`BoardState`)**: Moves simulate on reusable 1D `occupancy` and `tileGrid` arrays (`y * width + x`) with zero heap grid allocations per preview. Each moving arrow maintains a `Queue<Cell>` body; every simulation tick vacates all moving tails simultaneously before evaluating new head cells—allowing an arrow to legally follow into its own vacated tail while rejecting head swaps between twins. Cycle detection tracks `(Cell, Direction, Portal)` tuples whenever redirect tiles are active.
- **Reverse-Construction Generator (`LevelGenerator`)**: Uses a deterministic `xorshift32` stream (`RandomSource`) and 15 procedural `ShapeMasks` (filtered to largest 4-connected component). Candidate paths grow backwards from clear exit rays while favoring tight neighbor packing (`FreeNeighbours`) to avoid isolated single-cell holes. After reverse insertion passes full `TryMove` witness replay, bounded special-mechanic mutation injects portals, locks, twins, orbits, or chains and rolls back any mutation that fails `PuzzleSolver.Solve`.
- **Dual-Strategy Solver (`PuzzleSolver`)**:
  - *Static boards*: Monotone removal allows iterative greedy elimination in $O(N^2)$ previews worst-case.
  - *Dynamic (`Orbit`) boards*: Because moving obstacles break monotonicity, the solver switches to bounded DFS memoizing failed states by `"activeArrows:orbitIndices"` keys up to a configurable state budget (10,000 default / 20,000 campaign config).
  - *Non-repeating Hints*: `BoardState.Hint(excluded)` skips currently glowing arrows and lookahead-solves after alternative moves on dynamic boards so hints never guide the player into an unsolvable state.

### 3. Custom Rendering & Shaders
- **Single-Mesh Board & Particle Pooling (`BoardGraphic`)**: Renders all static tiles, rounded multi-bend arrow paths (quadratic Bézier corner smoothing), anti-aliased feathered edge quads, symbolic lock/key/twin/chain glyphs, and active flights + particle wakes inside one `VertexHelper` mesh per frame.
- **Ray-Sphere Planet Shader (`Assets/Celestial/Resources/Planet.shader`)**: Performs orthographic ray-sphere intersection in the fragment shader, projects surface normals into tilted planetary latitude/longitude coordinates, blends horizontal texture seams across `[0, 0.91]` UV strips, renders lit crescent/rim atmosphere, and shades an inclined elliptical ring plane with planet-disk occlusion and independent ring dust rotation.
- **Procedural Vector Icons (`Glyph`) & Sky Gradient (`SkyGradient`)**: Draws UI icons and all 12 zodiac symbols directly as triangulated canvas geometry rather than sprite sheets or system emoji fonts, ensuring crisp scaling at any DPI.

### 4. Scene-Editable Runtime UI & Safe-Area Scaling
- `CelestialApp.Layout(Rect)` scales a logical `390pt` portrait width (and adaptive `650–970pt` height) to fit device `Screen.safeArea` insets while `SkyBackdrop` extends full-bleed behind display cutouts.
- `ScreenLayout` maps runtime-created controls to serialized scene hierarchy slots by `(parent, key)`, enabling designers to open any of the 23 screens or 4 gameplay dialogs in Edit Mode via **Celestial → Page Gallery**, tweak transforms/styles in the Inspector, and preserve those edits cleanly during Play Mode.

### 5. Resilience, Security & Performance
- **Atomic-Style Dual-Generation Saves (`ProfileStore`)**: Writes alternate between `sky-0.json` and `sky-1.json` with a monotonic `serial`, SHA-256 integrity checksum (`serial|payload`), and `FileStream.Flush(true)`. Future schema versions switch the store to read-only mode to protect existing player saves from downgrades. Storing the initial `LevelData` JSON plus committed move IDs allows exact session and Undo reconstruction across app restarts or generator updates.
- **Zero-Internet Android Packaging (`OfflinePlayer`)**: Automatically removes `android.permission.INTERNET` from non-development Android Gradle manifests, keeping only `android.permission.VIBRATE` for waveforms.
- **Mobile Texture Optimization (`ArtImporter`)**: Automatically enforces platform texture overrides (`ETC2_RGB4` / `ETC2_RGBA8` on Android, `ASTC_6x6` on iOS) with mipmaps disabled and `isReadable = false` on packed background/world atlases.

### 6. Automated Testing & Benchmark Results
> Results below are recorded in [`Docs/Verification.md`](Docs/Verification.md) and [`Docs/Algorithms.md`](Docs/Algorithms.md). Raw local XML logs are excluded from the repository to avoid exposing machine-specific paths.

- **Standalone Core Benchmark** (3,000 seeds across campaign bands 6–130 on .NET 10.0.405):
  - **3,000 / 3,000 (100%)** passed geometry validation, solving, and full solution replay (`0` fallbacks).
  - **2.201 ms** average generation time · **0.054 ms** average independent solve time.
- **Unity Test Suites**:
  - **27 EditMode tests** (`Celestial.EditMode`): Core simulation, collision, undo, redirects, portals, dynamic lookahead hints, determinism, cancellation, Star Atlas provenance, ProfileStore checksum/recovery, Feedback priority queue, and 110-level campaign replay.
  - **15 PlayMode tests** (`Celestial.PlayMode`, 14 documented in `Docs/Verification.md` plus `SceneBindingTests`): Pointer hit testing, concurrent flights, pause/resume, rapid tap races, planet drag/inertia, chapter unlocks, Daily/Endless isolation, portrait safe-area layouts, and scene authoring binding.

---

## Technology Stack

| Category | Technology / Version |
|---|---|
| **Engine** | Unity `6000.4.6f1` (`0b051c2e5d54`) |
| **Language** | C# (Unity runtime/editor + `.NET 10` CLI benchmark), ShaderLab/CG, Objective-C++ (`.mm`), Android JNI, Node.js (`.cjs` asset tools) |
| **Rendering** | Universal Render Pipeline (`com.unity.render-pipelines.universal` `17.4.0`), 2D Renderer, Custom UI Shaders (`Celestial/Planet`, `Celestial/SkyTone`) |
| **UI & Input** | Unity uGUI (`com.unity.ugui` `2.0.0`), Unity Input System (`com.unity.inputsystem` `1.19.0`) |
| **Testing** | Unity Test Framework (`com.unity.test-framework` `1.6.0`), NUnit, `.NET 10` Benchmark |
| **Target Platforms** | Android (ARM64, IL2CPP, OpenGL ES 3, Min API 25 / Target API 36), iOS (Xcode project + UIKit haptics), Windows (`StandaloneWindows64` preview) |

---

## Screenshots and Gameplay Preview

| Home (Twilight) | Home (Sea Glass) | Guided Tutorial | Gameplay (Level 12) |
| :---: | :---: | :---: | :---: |
| <img src="Docs/Previews/Home.png" alt="Home Screen - Twilight" width="210" /> | <img src="Docs/Previews/AndroidSeaGlass.png" alt="Home Screen - Sea Glass" width="210" /> | <img src="Docs/Previews/Tutorial.png" alt="Tutorial Level 1" width="210" /> | <img src="Docs/Previews/StudioPlay.png" alt="Gameplay Level 12" width="210" /> |

| Advanced Mechanics (Level 83) | Daily Puzzle | Completion & Rewards | Theme Gallery |
| :---: | :---: | :---: | :---: |
| <img src="Docs/Previews/Advanced.png" alt="Advanced Mechanics Level 83" width="210" /> | <img src="Docs/Previews/Daily.png" alt="Daily Puzzle" width="210" /> | <img src="Docs/Previews/Completion.png" alt="Completion Screen" width="210" /> | <img src="Docs/Previews/Themes.png" alt="12 Astronomical Themes" width="210" /> |

| Star Atlas (88 Constellations) | Constellation Detail (Taurus) | Sound & Vibration Settings | Atlas Guide & Credits |
| :---: | :---: | :---: | :---: |
| <img src="Docs/Previews/Atlas.png" alt="Star Atlas" width="210" /> | <img src="Docs/Previews/Taurus.png" alt="Taurus Detail Chart" width="210" /> | <img src="Docs/Previews/StudioAudio.png" alt="Sound Settings" width="210" /> | <img src="Docs/Previews/Guide.png" alt="Atlas Guide" width="210" /> |

Additional architecture, algorithm, art, audio, and verification documentation is available in [`Docs/`](Docs/):
- [`Docs/Architecture.md`](Docs/Architecture.md) — Ownership boundaries, move transactions, scene editing, and runtime lifecycle
- [`Docs/Algorithms.md`](Docs/Algorithms.md) — Grid simulation, solver complexity, generator scoring, and benchmark data
- [`Docs/Atlas.md`](Docs/Atlas.md) — J2000 stereographic projection and `d3-celestial` provenance
- [`Docs/Audio.md`](Docs/Audio.md) — Audio synthesis, mixing channels, and haptic waveform mapping
- [`Docs/Art.md`](Docs/Art.md) — Texture atlases, planet maps, and asset creation notes
- [`Docs/CoreAPI.md`](Docs/CoreAPI.md) — Core C# API surface reference
- [`Docs/Verification.md`](Docs/Verification.md) — Editor tests, Android API 37 emulator checks, and release checklist

---

## Project Structure

```text
.
├── Assets/
│   ├── Celestial/
│   │   ├── Editor/                  # Build pipeline, ArtImporter, OfflinePlayer & Studio tools
│   │   │   └── Tools/               # LevelStudio, GeneratorStudio, ThemeStudio, PageGallery, PreviewScene
│   │   ├── Plugins/
│   │   │   ├── Android/             # CelestialFeedback.androidlib (VIBRATE manifest)
│   │   │   └── iOS/                 # CelestialFeedback.mm (UIImpactFeedbackGenerator bridge)
│   │   ├── Presentation/            # Planet materials, sky material, rounded panel & sample puzzle JSON
│   │   ├── Resources/
│   │   │   ├── Audio/               # Synthesized loop stems & 8 SFX cues (.wav)
│   │   │   ├── Sky/                 # Horizon triptychs, planet surface maps, Icon, Wordmark & Star
│   │   │   ├── Atlas.json           # Reduced 88-constellation catalogue + AtlasLicense.txt
│   │   │   ├── Board.prefab         # Procedural board prefab
│   │   │   ├── Inter-Regular.otf    # UI typeface + Inter-LICENSE.txt
│   │   │   ├── Planet.shader        # Ray-sphere globe & occluded ring shader
│   │   │   ├── SkyBook.asset        # 12 SkyThemes, campaign seed & progression bands
│   │   │   └── SkyTone.shader       # Horizon atmosphere tinting shader
│   │   ├── Scenes/
│   │   │   └── Celestial.unity      # Primary game & authored UI scene
│   │   ├── Scripts/
│   │   │   ├── App/                 # CelestialApp, PlaySession, Observatory, ProfileStore, Economy, LevelQueue
│   │   │   ├── Board/               # BoardGraphic, SkyBackdrop, SkyGradient, StarAtlas, StarChart
│   │   │   ├── Core/                # Pure C# LevelData, BoardState, PuzzleSolver, LevelGenerator
│   │   │   ├── Feedback/            # Feedback audio/haptic mixer, Haptics, TouchMotor
│   │   │   └── UI/                  # Panels, ScreenLayout, CelestialStage, MenuPages, PlayHud, PlanetView, Glyph
│   │   └── Tests/
│   │       ├── EditMode/            # Core, Atlas, ProfileStore & Feedback unit tests
│   │       └── PlayMode/            # AppFlow, BoardGraphic, Portrait & SceneBinding tests
│   ├── Scenes/                      # Unmodified URP 2D SampleScene template
│   ├── Settings/                    # URP 2D pipeline, Renderer2D, build profiles & scene templates
│   └── InputSystem_Actions.inputactions
├── Docs/                            # Technical documentation & UI preview captures (Docs/Previews/)
├── Packages/                        # Unity package manifest & lock file
├── ProjectSettings/                 # Unity project, input, graphics, quality & player settings
├── Tools/
│   ├── Atlas/                       # Node.js generator for Atlas.json from d3-celestial
│   ├── Benchmark/                   # Standalone .NET 10 puzzle generator & solver benchmark
│   ├── Compose.cjs                  # Procedural Node.js audio synthesizer for all 10 WAV files
│   └── Verify.ps1                   # Batchmode EditMode/PlayMode + benchmark automation script
├── .gitattributes                   # Git LFS binary rules and line-ending normalization
└── .gitignore                       # Unity, build, IDE, AI agent, and local report exclusions
```

---

## Getting Started

### Prerequisites
- **[Git](https://git-scm.com/)** and **[Git LFS](https://git-lfs.com/)** (`git lfs install` must be run once before cloning so textures, audio, and fonts are downloaded properly)
- **Unity Hub** with **Unity `6000.4.6f1`** installed
  - Optional build modules: *Android Build Support* (SDK, NDK, OpenJDK), *iOS Build Support* (macOS + Xcode), or *Windows Build Support*
- Optional for CLI tools: **.NET 10 SDK** (for `Tools/Benchmark`) and **Node.js** (only if regenerating `Audio/*.wav` or `Atlas.json`)

### Setup & Running in Unity
1. **Initialize Git LFS & clone the repository**:
   ```bash
   git lfs install
   git clone https://github.com/Satvik0001/Celestial.git
   cd Celestial
   ```
2. **Open in Unity Hub**:
   - Open Unity Hub → **Add** → select the cloned `Celestial` directory.
   - Ensure the editor version is **`6000.4.6f1`** and open the project.
   - Wait for Unity Package Manager to resolve dependencies from `Packages/manifest.json` and `Packages/packages-lock.json`.
3. **Open the game scene & play**:
   - In the Unity top menu, choose **Celestial → Open game scene** (or manually open [`Assets/Celestial/Scenes/Celestial.unity`](Assets/Celestial/Scenes/Celestial.unity)).
   - Switch the **Game** view to a portrait aspect ratio (for example, `1080 × 2340` or `390 × 844`).
   - Press **Play**.

### Running Automated Tests & Benchmarks
- **Unity Test Runner**: Open **Window → General → Test Runner** and run **EditMode** (`Celestial.EditMode`) and **PlayMode** (`Celestial.PlayMode`) tests.
- **Standalone Core Benchmark**:
  ```bash
  dotnet run --project Tools/Benchmark/Benchmark.csproj -c Release -- 3000
  ```
- **Headless Verification Script**: Close the Unity Editor and run:
  ```powershell
  powershell -File Tools/Verify.ps1
  ```

---

## Development Status

**Current Stage: Playable Feature-Complete Build (Pre-Release QA)**

- **Implemented & Verified**: Full Core puzzle engine, 15 silhouette generators, 9 special mechanic types, 12 astronomical themes with interactive shader planets, 88-constellation Star Atlas, Stardust economy, dual-slot checksum persistence, synthesized music/SFX, Editor authoring studios, Windows preview build, EditMode/PlayMode test suites, 3,000-seed solver benchmark, and Android ARM64 IL2CPP smoke testing on an API 37 emulator.
- **Remaining Before Commercial Store Release** (see [`Docs/Verification.md`](Docs/Verification.md)): Physical Android/iOS device profiling (frame pacing, thermal load, safe-area cutouts), physical hardware haptic and audio-loop auditioning, playtesting of late-game difficulty/modifiers, and production store bundle IDs/signing keys/icons.

---

## Developer & Portfolio

- **Developer**: `[Developer Name]`
- **Portfolio**: `[Portfolio Website URL]`
- **LinkedIn**: `[LinkedIn Profile URL]`
- **Contact**: `[Email / Contact Information]`

---

## License & Attributions

**Copyright © `[Year]` `[Developer Name]`. All Rights Reserved.**

This repository is made publicly accessible strictly for **portfolio showcase, code review, and technical evaluation**. No open-source license is granted; you may not copy, modify, redistribute, or use this project or its assets commercially without explicit written permission from the author.

### Third-Party Notices
- **Star Atlas Catalogue (`Assets/Celestial/Resources/Atlas.json`)**: Constellation line figures, star positions, magnitudes, and identifiers are adapted from [Olaf Frohn's d3-celestial](https://github.com/ofrohn/d3-celestial) under the **BSD 3-Clause License** ([`Assets/Celestial/Resources/AtlasLicense.txt`](Assets/Celestial/Resources/AtlasLicense.txt)).
- **UI Typeface (`Assets/Celestial/Resources/Inter-Regular.otf`)**: Licensed under the **SIL Open Font License 1.1** ([`Assets/Celestial/Resources/Inter-LICENSE.txt`](Assets/Celestial/Resources/Inter-LICENSE.txt)).
