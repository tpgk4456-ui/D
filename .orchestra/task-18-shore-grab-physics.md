# Task 18 — S0 shore: E-grab doesn't work and props fly into the sky (user playtest bug)

User report (Unity editor Play, desktop mode, S0): "I tried to pick up the oar with E — nothing happened. After a while the fish baskets and the oars flew up into the sky."

## Diagnosis so far (orchestrator)
- `Editor/SceneBuilder.Shore.cs` `ShoreProp(...)` creates each ShoreItem with a **non-kinematic Rigidbody and `useGravity = false`** ("Authored stacks stay put until picked up"). The BoxCollider is inflated by 0.025 m, so stacked baskets overlap each other and props overlap the sand MeshCollider → PhysX depenetration gives them velocity, and with no gravity/drag they drift upward forever. `ShoreItem.Update` only resets them after 30 m, then the cycle repeats.
- The oars are probably already drifting out of reach before the player gets there. On top of that, `ShoreSceneController.ToggleDesktopGrab` only raycasts 2 m from the head (~1.6 m high), and the fallback requires squared distance < 4 (2 m including the vertical drop), so a prop on the ground must be within ~1.3 m horizontally — too strict. There is also no on-screen feedback telling the player that E will work.

## Do
1. **Props stay put until grabbed.** Every ShoreItem rests kinematic (`isKinematic = true`, `useGravity = false`) from Awake until picked up (desktop or XR). On drop (desktop `DropDesktop`, XR select-exit), enable physics with gravity so it falls and settles on the sand. Do this at runtime in `ShoreItem` so the scenes already built behave correctly, and also update `SceneBuilder.Shore.cs` to author the same state. Make sure the XRGrabInteractable's own restore-on-detach logic does not put it back into a gravity-less dynamic state (`forceGravityOnDetach` etc.). Optionally add a little drag/angular drag and let a dropped prop go back to kinematic once it is asleep.
   Also grep the whole `Scripts/` + `Editor/` for other dynamic Rigidbodies with `useGravity = false` (S1/S2 obstacles, barrel, buckets, knot, boat) and fix any that can drift the same way.
2. **E-grab is forgiving.** Raycast up to 3 m (SphereCast radius ~0.15 is fine); the fallback picks the best item within 2.5 m horizontal distance in front of the player (angle ≤ ~40° on the floor plane, ignoring pitch), preferring the one closest to the view centre. The knot keeps working.
3. **Feedback.** While exploring in desktop mode, show a small prompt near the crosshair/bottom centre when E would do something: "[E] Pick up" / "[E] Put down" / "[E] Place in boat" / "[E] Pull rope" (localized in en + ko via the existing Strings resources, e.g. "[E] 집기"). Use the existing UI/legibility style; it must not overlap the DialogueBox/HintCard. Make sure the desktop help (F1) and PLAY_GUIDE.md (`vr_project/PLAY_GUIDE.md`) state the E controls correctly.
4. **Tests** (PlayMode, real physics, `DesktopMode.ForceDesktopForTests`):
   - Load S0, let physics run ≥ 20 s of simulated time (Time.timeScale may be raised): every ShoreItem's position stays within 0.05 m of where it started.
   - Stand at ~2 m horizontally from the first oar, look roughly at it, call `ToggleDesktopGrab` → it is held; walk toward the bow and place it → Q1 progress 1. Drop a basket on the sand → it falls and comes to rest on the sand within 3 s and does not rise afterwards.
   - Keep all existing tests passing (FullFlowSmokeTests etc.).

Roslyn source-check 0 errors / 0 warnings. Unity can't run in your sandbox — the orchestrator builds, runs EditMode/PlayMode and the Windows builds. Edit the main project (+ PLAY_GUIDE.md) only, not `_preview_copy`. Summarize the root cause and the changed files.
