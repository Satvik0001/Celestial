# Celestial decision log

## Initial architecture review

- Retain URP 2D and use uGUI with InputSystemUIInputModule. A shared coordinate system lets controls and puzzle input respect the same masks and safe area.
- Use custom geometry for continuous rounded arrows. Keep a single distinct head and symbolic cues for special rules. Reserve the strongest highlights for the selected path and its departing star. Midnight and indigo carry the sky, lavender, mint and peach carry the board.
- Use discrete movement and retain the traversed route for animation. A visual effect cannot free an occupied cell or change the outcome of a turn.
- Use reverse insertion for candidate construction. Replay witnesses because locks, linked paths and turn effects can invalidate an apparent solution. Use bounded search where removal order affects future legality.
- Use versioned local JSON and replayable moves. A generator change requires preserving the original puzzle or a compatible reconstruction path. Recover interrupted writes from a known good copy.
- Keep experimental mechanics independently testable. Technical validation does not establish that a mechanic is enjoyable. Player testing and mobile profiling remain separate release checks.

## UI and mobile rendering

- Use OpenGL ES 3 on Android. The first Vulkan build encountered a buffer allocation error on the test emulator. Recheck on physical GPUs before reconsidering Vulkan.
- Keep the planet illumination and rings stationary. The interactive surface has one rotation axis and responds to both horizontal and vertical gestures. Wheel scrolling supports desktop testing.
- Make Rosewater, Sunstone and Sea Glass selectable immediately. Reserve Emberfall, Jade Eclipse and Blue Hour for levels 30, 35 and 40. Browsing locked skies is free. There is no purchase flow.

## Integration review

- The solver can remove legal groups greedily on a stationary board. An orbit can block a previously open route after a move, so its solver branch memoizes active IDs and orbit positions. Tile rules and undo run through the same BoardState as a player move.
- Keep a single procedural board graphic for normal mobile board sizes. Render temporary stardust in the reusable mesh buffer. Dense custom boards need separate checks for touch spacing and uGUI vertex limits.
- Derive campaign stars and unlocked themes from consecutive campaign completions. Replays contribute to lifetime statistics without advancing the campaign. Daily wins are unique by UTC date.
- Use two independently recoverable save revisions. Preserve layouts with move histories to avoid coupling in-progress saves to future generation settings.
- Replace the six invented figures with Lyra, Vela, Ursa Minor, Corona Borealis, Pegasus and Andromeda. Keep slots 7–24 in the previous order and append the remaining 64 figures. Saves use campaign completions, so earlier wins remain credited.
- Use 88 J2000 sky figures with a single display scale per chart. The detail view identifies one catalogue star. The five reward stars count puzzle wins and are independent of the number of plotted stars.
- Keep the theme IDs unchanged. Each ID selects one of twelve landscapes and one of twelve surface maps. Only some planets have rings. Keep the ring plane still when rotating a planet.
- Review the automatic palette transition after a chapter, alternate tutorial move orders, slider geometry and swipe targets in the integrated UI. Verify device readability, thermal behavior and native feedback on hardware before release.
