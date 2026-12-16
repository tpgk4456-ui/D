# 09d: S0 mooring rope must be pullable in the headset

Unity 6000.6, XRI 3.6. The user has this project OPEN in the Editor: do NOT launch Unity, do NOT edit scenes/prefabs/.meta GUIDs/Packages/ProjectSettings, do NOT commit. The tree has many uncommitted changes; keep them. Only edit the files named here. Keep line endings as they are.

## Problem
`Scripts/Shore/ShoreKnot.cs` counts only displacement along `Outward` (world -Z from the stake). A headset player standing beside the stake pulls toward their body (X) and nothing counts. Only a 0.20 m sphere at the knot can be grabbed, not the rope. Re-arming in one grip needs a return to within 0.10 m.

## Changes (all under Assets/_Project)
1. `ShoreKnot`: for an XR hand, pull distance = magnitude of the hand displacement since the grip (clamped 0.5 m), in any direction. Desktop pull (`DesktopHeld`) keeps the existing Outward projection exactly, because turning the mouse moves the desktop grip. Put the choice in a small public static pure function so it can be unit tested.
2. Rope grip: `ShoreKnot` creates in `Awake` BEFORE `base.Awake()` one child GameObject "Rope Grip" (layer 0) with a NON-trigger CapsuleCollider (direction Z, world radius about 0.07) and adds it to `colliders` so XRI registers it (the near caster ignores triggers). Add a public method, e.g. `FitRopeGrip(Vector3 knotEnd, Vector3 bowEnd)`, which places it in world space along the rope, compensating for the knot's lossy scale; no-op if the child doesn't exist (EditMode) or the ends have not moved. `ShoreMooringRope.Step` calls it with the line's endpoints. The collider is enabled only when `!DesktopMode.IsActive` and the rope is not done, so desktop aiming and boat selection don't change.
3. `ShoreWalkArea.Walk`: ignore colliders belonging to a `ShoreKnot` (GetComponentInParent), so the rope never blocks walking. The stake's own collider must still block.
4. `ShoreQuestState.PullKnot`: keep PullDistance 0.25 and existing re-arm at <= ResetDistance and on release. Additionally, after a counted pull track the peak distance; when the hand backs off by >= 0.12 m from that peak, re-arm, but then the next count requires moving outward again by >= 0.12 m from the lowest point since re-arming AND distance >= 0.25. So: holding, continuing outward, jitter (<0.12 m), and slowly returning from 0.5 to 0 must never add a count. `ReleaseKnot` clears all of this.
5. Haptics: on each counted XR pull send a short impulse (about 0.6 amplitude, 0.12 s) to the selecting interactor if it is an `XRBaseInputInteractor` (check the actual XRI 3.6 API in Library/PackageCache/com.unity.xr.interaction.toolkit@*). Must work without a haptic device.
6. `ShoreSceneController.BeginKnotPull`: when the oars aren't loaded, the first attempt still uses `BarkOnce("S0_14")`, later attempts repeat it with `Story.Bark("S0_14")` (look at WalkingStoryController.WarningBark for the HasSeen pattern).
7. Hint T0-4 in Resources/Dialogue/ko/S0.json and en/S0.json (text only):
   ko: `매듭이나 밧줄을 그립으로 잡고 몸 쪽으로 힘껏 당기세요 (3번)`
   en: `Grip the knot or the rope and pull it hard toward you (3 times)`
   Add the matching exception in `Tests/EditMode/DialogueScriptSyncTests.cs` `UpdatedHint` (scene 0, id T0-4).
   Update EDITOR_GUIDE.md only if it describes the rope pull.

## Tests
- EditMode `ShoreQuestStateTests`: partial back-off then pull counts; slow return, jitter, and continued outward motion do not; release clears. Existing tests must stay valid without weakening.
- EditMode: XR pull counts sideways (±X), toward +Z and up; desktop counts only outward.
- PlayMode `ShoreRopePlayTests`: a sideways XR pull test modelled on `XrGrabFollowsTheHandAndReleaseReturnsWithoutAwardingExtraPulls`, three pulls in one grip with partial back-off, until RopeDone.

## Done when
Code compiles logically against XRI 3.6 (you may try an offline compile if the repo has a way; Unity tests are run by the reviewer). Final message: files changed and anything uncertain.
