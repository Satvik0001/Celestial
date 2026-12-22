# Celestial architecture

The starting project uses Unity 6000.4.6f1, URP 17.4.0, Input System 1.19.0, uGUI 2.0.0 and Test Framework 1.6.0. Keep the render settings. The template supplied a scene, rendering profiles and an input actions asset. There was no existing puzzle code or game art.

## Ownership

- Core owns the rules. LevelData describes a reproducible initial position. BoardState owns mutable state for one playthrough. Cell coordinates increase right and up. Positive IDs identify arrows independently of drawing order. Each preview refills reusable flattened occupancy and tile arrays with constant time cell queries.
- The generator proposes layouts. The solver uses the same move rules as gameplay. Budget exhaustion is inconclusive. Publish only validated layouts, including fallbacks. A hint needs a complete winning continuation.
- The board translates pointer positions into candidate IDs and draws paths using Canvas geometry. Explicit portal transitions keep disconnected path segments separate. Particle and animation state is disposable.
- The application owns navigation, progress, audio and device feedback. A safe area canvas contains controls and the board. Full screen sky artwork extends behind cutouts. Modal overlays must intercept pointer events.
- Editor tools consume runtime contracts. Editor play previews pass level JSON through SessionState. Keep preview results separate from player progression.

## Scene editing

CelestialStage connects the portrait canvas, safe area, board, backdrop, SkyBook, audio and screens. Page Gallery activates a saved screen for editing. Its 390 by 844 reference layout switches to a screen overlay and fits the device safe area at startup. BoardGraphic reads a sample puzzle in Edit mode. Gameplay always uses the live board state.

ScreenLayout stores references to authored controls by parent, role and occurrence. Keep bound controls under their original parents. Renaming and reordering are supported. Move and resize controls with RectTransform. The offsets from the reference layout follow the responsive layout on other screens. Static text, font, style and tint can be edited on their components. Counters, slider values, atlas entries and other live data can change during play. Additional decorative children persist. The page methods bind interactions and supply state-dependent elements, including extra chart rows on taller displays. Standalone test hosts can still construct a UI without the game scene.

## Move transaction

Resolve each tap against the active board. Blocked releases leave the puzzle intact and consume one heart in modes with hearts. Repeated blocked taps during recoil do not consume extra hearts. A valid release commits linked pieces and turn effects, retains undo state and persists progress. A flying arrow is excluded from hit testing. Other active arrows can be released during flight. Wait for the last effect before advancing and reject callbacks from abandoned sessions.

## Interactive sky

PlanetView captures one pointer and expresses the gesture in local canvas units. It locks to the first drag axis and adds an exponentially decaying angular velocity on release. Reduced motion allows direct manipulation and suppresses drift and inertia. Planet.shader computes sphere normals and an inclined ring plane from the view ray. The surface and ring textures have independent rotation rates. The PlanetView Inspector controls turn duration, relative ring speed and drag sensitivity. SkyTheme selects the correct landscape column and world surface row. SkyBackdrop crops to fit while anchoring the horizon near the bottom. LandscapeTile draws thumbnail scenery with a rounded mesh. Preview pages use a temporary palette and never change the save until a player selects an available theme.

StarAtlas loads the compact text asset on first use. It projects each figure once and shares its points with cards, detail maps, completion screens and unlock screens. The scroll view recycles cards around the visible rows and preserves the campaign index when sorting. The [data guide](Atlas.md) covers sources and mapping conventions.

Keep theme IDs stable when authoring SkyBook. IDs 0 through 8 follow the campaign in five-level increments. IDs 9 through 11 are available from the start. Check the theme grid and save validation together if adding themes.

## Runtime boundaries

CelestialApp owns the page history, lifecycle and current PlaySession. Panels builds controls in logical portrait units on a centered safe area. PlayHud and MenuPages populate a replaceable page surface. BoardGraphic lives outside that surface so pausing can hide and suspend a flight while the page changes. On resume it continues from the retained elapsed time.

LevelQueue prepares one puzzle ahead. It extracts settings from SkyBook on the main thread, then runs the rules and solver on a worker. A new request can cancel an obsolete job. The application also checks a request number before presenting a finished result. Campaign uses the configured campaign seed, daily uses the UTC calendar date and endless uses the current saved seed.

PlaySession records successful move IDs in an Expedition slot and records completion before the final flight. Undo removes the last recorded command and restores the prior orbit indices. Restart clears the command list. Hint usage remains associated with that attempt. The board solver may apply and undo temporary moves, so never share a live BoardState with a concurrent worker.

ProfileStore alternates two JSON files under the Observatory directory in persistent data. Each contains a revision number, payload and checksum. Load selects the newest valid revision and protects a newer unsupported schema from writes. Each active slot stores the starting layout and command history, which lets restore rebuild undo history even after a generator update. Campaign, daily, endless and replay have separate slots. Starting a different replay replaces the previous replay. Studio previews bypass disk saves.

See [rule costs and generation](Algorithms.md), [core contracts](CoreAPI.md), [artwork](Art.md) and [audio](Audio.md) for implementation details.

## Implementation conventions

Use the Celestial namespace, PascalCase for types and methods and camelCase for serialized fields. Keep logic free of Unity object lifetimes, frame timing and global random state. No scene searches in hot paths. Prefer local ownership and explicit callbacks. Put UnityEditor code in the editor assembly or guard editor hooks. Test generated layouts by replaying moves. Record environment and measurement conditions for performance claims.

## Integration order

1. Test deterministic moves, then connect pointer selection, geometry and completion.
2. Verify generator output, solver hints and difficulty across seeds.
3. Integrate sky, navigation and shooting stars, then progression, saves and feedback.
4. Verify each special rule in isolation and in generated boards before rollout.
5. Exercise lifecycle, persistence recovery, aspect changes and input races. Profile device builds before certifying performance.


## Editor workflow

Use the Celestial menu. Generator Studio exposes the runtime configuration. Batch increments both seed and level ID, permits cancellation between candidates and exports replayed results without overwriting existing files. Open any preview in Level Studio for editing. Level Studio temporarily selects the game scene as the Play Mode start scene and restores the previous selection when preview ends.

In Level Studio, drag through adjacent cells from tail to head. The final segment sets direction. Select an arrow and expand its inspector to adjust its cells or links. Set matching reciprocal twin IDs or assign the unlocking arrow ID to a locked arrow. Tile coordinates start at the bottom left. Wormhole destinations must be reciprocal. An orbit starts with its own tile cell followed by its other positions. Fragile tiles need a trigger ID. Right click to erase. Use Save draft for incomplete layouts. Validate, Export and Play require successful solver replay. Play expects the Celestial bootstrap scene.

Theme Studio previews palette entries from the SkyBook asset. Adjust the serialized fields, inspect the illustrative gradient, arrow swatches, animated stars and trail, then save the library. Check the final appearance in gameplay.
