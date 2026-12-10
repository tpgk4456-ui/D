# Task 21 — S1 sail, bucket and ambient lightning

Tasks 19, 20 and 22 are preserved. No edits to `_preview_copy`, mainland/shore builders,
character generation, expression FBXs or character model selection. The existing task 19
contextual `prompt_bail` remains the only contextual bail action cue, including its busy,
pause and XR hover/selection gates.

## Changes and tuning

- `SceneBuilder.cs`, new `SceneBuilder.StormRig.cs`, `SwingingBoom.cs`: retain the hull's
  mast, extend it to a 6.05 m raised yard, and lash the blue sail into a tight bundle.
  Replace the imported combined sail/boom mesh with a bare shaft using the original
  swing pivot, collider, head-height crossing, creak and penalties. Save its -65 degree
  resting pose with a separate authored zero centre so deserialization cannot double
  the resting rotation. The sail/yard bounds are tested above +28 degrees from 1.3–2 m
  camera heights with the authored ±2 degree pitch / ±3 degree roll, and for no ray/bounds
  intersection throughout the real S1 reveal/approach event.
- `SceneBuilder.BoatMissions.cs`, `BailingController.cs`, `BailingModel.cs`, `DesktopMode.cs`:
  create a hollow, faceted vertex-colour wooden bucket with stave colours, bands, handle,
  soft pulsing rim, primitive collider, kinematic XR grab and explicit handle attach point.
  The scaled rim clears the starting water surface; the base rests beside the player.
  Desktop B reads held state through the Input System and repeats every **0.7 s**.
  Each **0.6 s** animation starts at the right hand, dips, lifts, tips over the starboard
  gunwale, plays `water_scoop` / `water_toss`, emits a small splash and returns to rest.
  VR keeps the existing below-water fill / outside-hull toss logic. The existing tapered
  hull water mesh refreshes after each toss on the same frame.
- Water starts at **0.75** when the mission unlocks at 40 seconds of unpaused play.
  A toss removes **0.15** (formerly 0.08); ingress remains **+0.012/s**.
  Six tosses empty the starting flood even with ingress during every 0.7 s cycle.
  Efficiency is `1 - 0.35 * max(0, level - 0.3) / 0.7`: 100% through 0.3,
  82.5% at 0.65, and a **65%** floor at full water.
- `Resources/Dialogue/{en,ko}/S1.json`, `Resources/Strings/{en,ko}.json`, both
  `vr_project/story/dialogue_script*.md` references and `vr_project/PLAY_GUIDE.md`:
  consistent wooden bucket / 나무 양동이 wording, held-B help, and current tuning.
- `StormLightning.cs`, new `StormLightningModel.cs`, `SceneBuilder.cs`: reuse the existing
  branched jagged emissive white-blue bolt mesh and unfogged shader in **both S1 and S2**.
  Dedicated seeded PRNGs (2101 / 2102) choose **6–14 s** intervals, **±70 degree** azimuth,
  far-sky distance **110–620 m**, **0.15–0.3 s** bolt visibility, **2–3** pulses and **1/4**
  sheet flashes without a bolt. A cached spatial thunder source plays after the distance
  / 343 delay, clamped to **0.3–2 s**. No gameplay lightning hazard code changed.
- Global light pulses last **100 ms**, spaced **380 ms** apart (at most three in any
  second); ambient peaks at **2.5×**, directional gain at **+0.18**, sky exposure gain
  at **+60%**, with a smaller fog/cloud brightness lift. Use a private reusable skybox
  material and property blocks; restore baseline lighting/sky on cancellation or disable.
  `StormAccessibility.ReduceFlashing` defaults false, halves all gains (and the bolt),
  and leaves a single pulse. It also takes effect during an active strike.
- Ambient lightning's LateUpdate runs after dialogue updates. It cancels and freezes
  its clock during any Jesus DialogueBox line or S1 reveal/selection, cancels delayed
  thunder too, and stops when weather becomes calm. S3 contains no ambient controller.
- `SceneSnapshot.cs`: writes **S1_lightning.png** from the forced silent strike peak;
  story snapshots respect the Scripture/light-phase suppression as well.

## Verification

- Roslyn source check discovers all current sources and compiles Runtime, Editor,
  Tests.EditMode and Tests.PlayMode: **0 errors, 0 warnings**.
- Standalone execution of applicable pure-model NUnit methods: **103 passed, 0 failed**,
  including updated water/efficiency tests, six-toss emptying, 1,000 seeded lightning
  events, interval ranges, pause/resume, sheet probability and reduced-flashing behavior.
- Localization audit: **87 keys/language**, 73 referenced keys; no missing keys,
  language mismatch or corrupt strings.
- Added component and scene assertions for Scripture/light-choice suppression, restoration
  after calm, reduced flash intensity, sail elevation/LOS, bucket/XR wiring, held repeat,
  release and water-plane updates. `StormBoatPlayTests` injects a held/released Input System
  keyboard state through the real DesktopRig polling path. Existing scene-model number
  assertions were updated; task 19 prompt tests are unchanged.
- Artifacts: `Temp/Task21SourceCheck/{results,standalone-results,localization-audit}.json`.
  Unity cannot run in this sandbox as stated in the brief. The orchestrator must rebuild
  scenes, execute full EditMode/PlayMode suites (including FullFlowSmokeTests), and render
  the snapshots; no runtime/snapshot success is claimed here.

## Skill guidance applied

Unity using-unity; lighting/VFX (reuse the main directional light, small CPU particle burst);
physics (simple bucket collider, kinematic XR grip); audio (one cached spatial thunder
source with distance delay); input and input-correctness (held state versus press edge);
testing (pure models plus focused scene/input assertions); hz-immersive-designer (bounded,
spaced flashes and reduced-flashing option); hz-unity-code-review (cached references,
reused renderers/material blocks/audio, no per-frame searches or steady-state allocations).
