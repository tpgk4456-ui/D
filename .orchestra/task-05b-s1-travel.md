# Task 05b — S1: the boat really travels, with a sense of speed

## Context
Read `.orchestra/task-05a-s1-rowing.md` first; 05a is implemented and verified (rowing-only S1, `BoatSpeedModel` with `Speed`/`Distance`/`RouteLength`=160 m/`Progress`, `SwingRowing`, visual oars). Also read `.orchestra/task-02-idyllic-s0-s1.md` for the S1 Idyllic background (`SceneBuilder.Idyllic.cs` → `CreateIdyllicLake`, `IdyllicRevealClear`, tests in `IdyllicBackgroundTests.cs`).
Until now the boat stays at the world origin and "progress" is abstract. Now the boat must actually move forward through the lake as the player rows, so rowing feels fast.

## Requirements
1. **Boat travel** — new runtime component `BoatTravel` (Scripts/Boat): each frame sets the `Boat Root` world position to `startPosition + startForward * BoatProgress.Distance` (kinematic; keep its rotation and `BoatRocker` rocking on top — make sure rocking and travel don't fight: e.g. rocker rotates a child or applies local rotation only). The XR rig is a child of the boat, so the player moves with it. No pitch/roll from travel, smooth motion only (speed already smoothed by the model) for VR comfort.
2. **World layout**: choose the boat start position so the whole route (start → start + 160 m) AND the light reveal (light starts `LightRevealModel.StartDistance` = 120 m ahead of the boat's position when rowing completes, approaching to 28 m) stay inside the S1 lake mesh (`Water_Storm_Boat`, roughly ±250 m — measure its real bounds in the generator) with ≥ 30 m margin. E.g. start at z ≈ -100. Make sure `StormEvents` computes the reveal from the boat's position at the moment rowing completes (it uses `boat.position` — verify).
3. **Things that must follow the boat** (check each, fix where needed): rain particle emitter (currently fixed at (0,10,25) in `CreateEnvironment` — for S1 parent/offset it to the boat or update it each frame), ambient lightning placement, hull water mask (`HullWaterMask`), spray, audio sources, interaction prompts/hint cards/subtitles (head-relative, should be fine), and `SceneSnapshot` S1 shots (they should still frame correctly at the start position).
4. **Idyllic S1 background**: re-plan `CreateIdyllicLake` around the new route (keep the same prefab families and look, deterministic, ≤ 350 instances):
   - Keep a clear travel corridor: no instance bounds within |x| < 8 m of the route centre line over the whole route.
   - Keep the reveal corridor clear relative to the **final** boat position (the existing 280 m-wide box from the boat through +140 m, now measured from the end of the route).
   - Distant shoreline ring/cliffs around the lake as before (adjust centre/radius so it surrounds the route, still inside the lake bounds).
   - **Passing scenery for speed**: water-plant patches (LilyPads, Waterlily, Reeds, Cattail; no FloatingLeafs) and a few small rocks (Rock_Small/Stones) along both sides of the route at 8 ≤ |x| ≤ 35 m, spaced every ~6–12 m along the whole route, so things visibly stream past.
   - Update `IdyllicBackgroundTests` S1 expectations (corridor checks relative to the route and final position, counts). S0/S2/S3 output must remain identical.
5. **Speed effects** (all scale with `BoatProgress.Speed`, zero when stopped, smooth):
   - Bow wake/spray particle system at the bow (white water foam, emission rate and start speed ∝ speed), plus two side foam trails along the hull waterline.
   - Rushing water / wind loop audio at the bow: volume 0 → ~0.6 and pitch 0.9 → 1.15 with speed (use an existing clip from the project's audio catalog; list which).
   - Rain tilts slightly toward the player with speed (rain direction relative to boat motion) — optional if cheap.
   - Do NOT use camera FOV change, camera shake, or head-locked speed lines (VR comfort).
6. Gameplay flow unchanged: dialogue pauses stop the boat (speed model paused → BoatTravel holds position), reveal stops rowing and the boat glides to a stop (decelerate within ~2 s instead of an instant stop), selection → S2.

## Tests
- EditMode: `BoatTravel` moves the boat by exactly `Distance` along the start forward; route + reveal stay inside lake bounds with ≥ 30 m margin; rain emitter (and other listed followers) are parented to / follow the boat in S1; wake emission is 0 at speed 0 and increases with speed; Idyllic S1 corridor rules above.
- PlayMode: rowing on desktop (hold R) for a few seconds moves the boat forward in world space; the full-flow smoke test still reaches S3.
- Keep all other tests passing; list every test changed and why.

## Constraints
- Never edit `Assets/Idyllic Fantasy Nature/`. No change to S0/S2/S3. Do not launch Unity. Compile for Unity 6000.6.2f1 (check against installed assemblies). New runtime folders need an `.asmref` to `EyesOnTheLight.Runtime`.

## Final message
Start position and route, what follows the boat and how, S1 Idyllic counts by group, speed effects and the audio clip used, every test changed/added.

## Carry-over fixes from 05a verification (orchestrator's Unity run)
05a built fine; PlayMode 30/30 passed; EditMode 407 total, 392 passed, **5 failed**:
1. `SceneBuilderTests.BoatRowingAndRockingPauseWithoutTranslatingBoatOrTiltingCamera` (line ~860): `Expected: (0.00, 0.07, -4.15) But was: (0.00, 0.07, -4.15)` — exact Vector3 equality on float data. This test's premise (boat never translates) is now obsolete because of this task: rewrite it as "rowing pauses during dialogue/reveal, rocking never tilts the camera, and the boat only translates along its start forward by `Distance`", comparing vectors with a tolerance (e.g. `Vector3.Distance < 1e-4`).
2. `TitleContextTests.TitleAndEveryPromptFitWithCrispReadableText(English|Korean, True|False)` — `World-space text is too small: Interaction Prompt/Action` (thrown from `SceneSnapshot.VerifyStoryText`). The new S1 rowing prompt text (swing hint) is too long for the gold key-cap prompt's action line, so best-fit shrinks it below the readability minimum. Shorten the prompt action strings (en/ko, VR and desktop) so they fit at the normal size — e.g. VR "Swing to row" / "흔들어 노 젓기", desktop "Row" / "노 젓기" next to the `[R]` key cap — keep the longer explanation only in the `T1` hint card. Do not lower the readability threshold.
