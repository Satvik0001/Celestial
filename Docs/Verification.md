# Celestial verification

Unity 6000.4.6f1 ran on Windows in a separate working copy. This kept the original editor session open. The project uses URP 17.4, the Input System and uGUI. All generated test profiles used separate directories.

## Latest test results

- All 27 [EditMode tests](Results/EditMode.xml) and 14 [PlayMode tests](Results/PlayMode.xml) passed. Both runs used the Android target with the Windows editor.
- The latest tests check 88 distinct constellations, 767 plotted positions, finite map coordinates, valid line endpoints, Vega's catalogue ID, 12 zodiac symbols, 12 separate environment and planet texture regions, atlas scrolling, chart browsing and the attribution view. See [the visual guide](Atlas.md).
- Tests cover a horizontal pointer drag, a vertical flick, release inertia, idle motion, second-pointer rejection, reduced motion and wheel input. Other checks cover locked previews, applying a starter theme, reloading its ID and switching back to automatic chapters.
- Compare [home](Previews/Home.png) and [turned](Previews/Turned.png) to inspect cloud rotation with a fixed ring plane. These 468 × 990 captures disable ambient drift to isolate rotation.
- All 3,000 benchmark puzzles passed geometry, solver and solution replay checks. None used fallback layouts. Seventeen contained fewer arrows than the requested target. Mean desktop generation took 2.201 ms and solving took 0.054 ms. See [Algorithms](Algorithms.md) for the environment, allocation figures and difficulty counts.

## Android player

The ARM64 IL2CPP build used OpenGL ES 3, minimum API 25 and target API 36. Android SDK tools verified the v2 APK signature, portrait declaration and absence of INTERNET permission. VIBRATE is present. The APK uses local test signing and the provisional application ID `studio.celestial.arrowpuzzle`.

The 39,842,883-byte APK has SHA-256 `E0EFC30CD26FC74E6099241C9D5AAEAB0F3F0FBDFDA894CDAE41461E71377EE5`.

On a 1080 × 2400 API 37 x86-64 emulator with ARM64 translation, installing over the previous build retained [level 2](Previews/SkyHome.png). A horizontal swipe moved the planet surface. Selecting [Sea Glass](Previews/AndroidSeaGlass.png) changed the home sky, [arrows and HUD](Previews/AndroidPuzzle.png). Four taps [cleared level 2](Previews/Completion.png) for 33 stardust. The [daily puzzle](Previews/Daily.png) opened afterward. A single dumpsys meminfo reading on the gameplay screen gave 438,950 KB total PSS and 630,672 KB RSS. The emulator reported zero for the separate graphics category. Physical-device memory, startup time, battery use, haptics and sustained frame rate remain unverified.

## Windows preview

The 64-bit Windows player compiled successfully. The packaged executable, companion files and Celestial.dll were checked. The latest standalone Windows build has not had a separate interactive playthrough. The automated pointer and visual tests ran inside the Windows editor.

## Reproduction

- Unity Test Runner, EditMode assembly Celestial.EditMode. Coverage includes movement, self collision, linked release, redirects, portals, sequence dependencies, dynamic search, hints, cancellation, serialized progression, corrupted saves and feedback preferences.
- Unity Test Runner, PlayMode assembly Celestial.PlayMode. Coverage includes pointer targeting, input blocking, animation pause, rapid moves, restart, application suspension, saved undo, chapter boundaries, navigation, daily and endless sessions.
- The desktop benchmark command, environment, distribution and allocation totals are in [Algorithms](Algorithms.md). The benchmark exercises the runtime Core files directly.
- Visual review used Unity's render-to-texture camera on Direct3D 11. The same uGUI canvas runs as a screen overlay in the game. Captures are in [Previews](Previews).
- For a repeatable layout check with graphics enabled, run the PlayMode test named ShortTallAndInsetPhones. Pass `-celestialPreviews` to write its frames into the project's Proof directory. The test-only camera places the real UI into phone-shaped render targets and checks bounds, including simulated cutouts. On a null graphics device the test checks the layout numerically.

## Issues found during development

- A self-collision fixture aimed at a vacating tail. It now targets the occupied body.
- The initial EditMode audio test tried to trigger a lifecycle event through SendMessage outside play mode. The component now has idempotent initialization.
- The first camera captures showed blank navigation circles and missing constellation graphics. Both custom graphics now explicitly require CanvasRenderer. Later captures showed their meshes correctly. Text now uses canvas scaling to rasterize at the displayed size.
- The tutorial now follows the remaining arrows if the player chooses a different valid order. Automatic theme changes take effect at the chapter boundary.

- On the latest workspace revision three tests assumed the earlier sequential flights and Endless win panel. Updated assertions cover immediate input for other arrows, ignoring taps on flying arrows and automatically starting the next Endless puzzle. A fourth failing case exposed a missing callback after a blocked animation. That handler now fires once and repeated taps during recoil cannot consume extra hearts.

## Release checks still needed

1. Test a physical Android phone and iPhone with narrow and tall aspect ratios. Check real safe-area insets, one-finger input, accidental multi-touch, native feedback and suspend/resume during a flight.
2. Use Unity Profiler, Frame Debugger and Memory Profiler on representative devices. Compare 60 and 30 fps, prolonged runs, thermal load, overdraw, retained memory, generation spikes and storage latency. Desktop times do not establish mobile frame rate or battery performance.
3. Audition both loops over at least two boundaries. Verify OS vibration controls, interruptions, silent mode and quiet bedtime.
4. Playtest the tutorial, stardust balance, late-game dependency depth and each experimental modifier. Each modifier can be disabled through custom progression bands. Very dense hand-authored boards require touch and vertex-count checks.
5. Use a release-owned application ID, signing credentials and store-specific icons before publishing. No production signing or publishing was performed. iOS requires an iOS module and Xcode on a Mac. This Windows installation only has Android, Windows and WebGL player support.
