# Audio and tactile feedback

Paper Moons is an original 72-second instrumental in 6/8. The plucked bass and nylon-string pattern support a mallet melody, soft keys and brushed percussion. A quieter middle section shifts the melody to strings. The music file keeps the existing Drift resource name. Halo is a separately mixed 24-second shoreline loop. Synthesized wave wash crossfades across the seam.

Select Audio in the Celestial scene to adjust music, ambience and effects gains. Replace the loop clips on the Music and Ambience child AudioSources. The Feedback component exposes all eight one-shots. Button and Selection give short wooden taps. Blocked uses a pair of low knocks. Release combines an airy glide with a pitched pluck. Transform uses a short strum. Hint plays a ceramic two-note answer. Complete and Unlock have distinct ascending cadences. Three effect voices handle overlapping cues.

All ten WAVs under Assets/Celestial/Resources/Audio are mono 32 kHz, 16-bit PCM. The arrangement and synthesis source is Tools/Compose.cjs. Running `node Tools/Compose.cjs` from the project root replaces all ten files. No sample packs or dependencies are required.

The Sound page exposes music, effects and a combined vibration toggle. Setting Music to zero silences both the instrumental and shoreline. Quiet bedtime suppresses all tactile output. The editor does not vibrate.

## Haptic controls

Choose **Audio → Feedback → Vibration** in the scene. The five Inspector multipliers control groups of actions. A value of 1 uses the defaults. Zero mutes the group. The device determines how the requested levels feel.

| Group | Action | Feedback |
| --- | --- | --- |
| Controls | Button or page swipe | Light tick |
| Controls | Toggle or theme selection | Slightly stronger click |
| Moves | Successful arrow tap | One short pulse at selection |
| Assistance | Undo or hint | Two soft pulses, falling for undo and rising for a hint |
| Assistance | Confirm restart or retry | One firm click |
| Assistance | Continue after losing hearts | Two rising pulses |
| Blocked | Obstructed arrow or unavailable help | Two quick pulses with a softer second beat |
| Rewards | Win or unlock | Two rising beats for a win and three for an unlock |

Feedback resolves simultaneous cues once per frame. An action takes priority over its button click. The release and star transformation sounds continue without extra vibration. Muting, quiet bedtime, focus loss and pause cancel pending patterns.

Android uses [touch feedback and vibration waveforms](https://developer.android.com/develop/ui/views/haptics/haptics-apis) with touch settings respected. Fixed-strength devices use system taps and shorter timed patterns. iOS uses [UIKit impact feedback](https://developer.apple.com/documentation/uikit/uiimpactfeedbackgenerator/impactoccurred(intensity:)) with the same pulse spacing.

## Checks

Peak levels are at most 81% of full scale. The loop joins differ by 47 PCM counts for Drift and 1254 for Halo. All one-shots begin and end at zero.

On both mobile platforms, listen across two loop boundaries after import. Verify independent gain controls, mute, app interruption and resume, rapid selection followed by rejection, reward pulses and system haptic suppression. Confirm quiet bedtime on physical hardware. Native builds, subjective listening and hardware output require separate verification.
