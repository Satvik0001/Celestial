# Celestial delivery plan

| Stage | Owner | Acceptance check | State |
| --- | --- | --- | --- |
| Inventory and design | Astra and integration | Review the template, player settings, dependencies and interfaces | Reviewed |
| Rules and generation | Core | Replay validated solutions, deterministic seeds, undo and bounds tests | 3,000 seeds and 110 campaign levels passed |
| Board and release | Board | Hit testing, paths, blocked cues, pause and accessible animation | PlayMode tests passed |
| Production art and audio | Integration | Import original assets, verify visual hierarchy and independent audio channels | Inspected renders, mixer and clip tests passed |
| Flow and persistence | Integration | Recover a mid-level session and complete each mode | Campaign, daily, endless and save tests passed |
| Authoring | Astra | Validate, preview, export, edit and play in isolation | Windows created in tests, manual authoring pass pending |
| Integration and QA | Team | Compile player and editor code, run edit and play tests and record limits | See Verification.md |
| Home and themes | Integration | Drag and flick, stationary rings, reduced motion, 12 distinct landscapes and globes, campaign rewards and save IDs | All 12 previews rendered |
| Star atlas | Integration | 88 star figures, 12 zodiac symbols, scroll recycling, chart navigation, data attribution | Test suites passed with 27 EditMode and 14 PlayMode cases |
| Android smoke test | Integration | Install over earlier build, verify saved level, swipe, select theme, clear a puzzle | Passed on API 37 emulator |
| Device acceptance | Release | Profile on representative phones, test native feedback, signed builds and playtest special rules | Pending |
