# Task 09b - VR display (both eyes), readable panels, arm-swing walking and rowing

Project: this folder (Unity 6000.6.2f1, URP 17.7, OpenXR 1.18, XRI 3.6). Runtime asmdef: EyesOnTheLight.Runtime.

## Evidence (reproduced by rendering each eye separately with a mock HMD, and seen live on Quest 3 over Quest Link)
- With Single Pass Instanced on PC (D3D11) every uGUI Canvas is drawn ONLY IN THE LEFT EYE (title, dialogue, also a plain
  Image with a correct stereo-instanced shader). No URP setting changes it. Multi Pass draws UI in both eyes in S0-S3.
- S2 dialogue panel (2.4 m away, -20 degrees) sinks into the storm waves. S0 props cut through it.
- Wrist quest log is visible nearly always in VR: localPalmNormal = up faces the head whenever a controller is held normally,
  so a second window appears next to the dialogue.
- S0 in VR has no walking by arm swing (only stick teleport). Players swing both controllers UP AND DOWN and nothing happens.
- SwingRowing samples only tracking-space Z velocity, so up/down swinging is ignored. It also detects a stroke from a 0.4 s
  average crossing 0.5, so continuous swinging never falls below the threshold and only the first stroke counts.
- S3 result texts have no backdrop and cover the face of Jesus.

## Rules
DO NOT launch Unity or the `unity` CLI (the user has the Editor open). No git commits. Do not edit .unity, .prefab, Packages/,
`Assets/Idyllic Fantasy Nature/`. The ONLY .asset edit allowed is the single line in item 1. Runtime-only changes otherwise.
The tree has many uncommitted changes by others: never revert or reformat; small targeted edits. New files need .meta files with
fresh GUIDs. DESKTOP MODE AND EDIT-MODE TEST BEHAVIOUR MUST STAY IDENTICAL: gate all of this on "headset"
(= Application.isPlaying && !DesktopMode.IsActive && DesktopMode.HeadsetAvailable()) or on pure models.

## 1. Both eyes on PC
- `Assets/XR/Settings/OpenXR Package Settings.asset`: in the object named `Standalone` only, `m_renderMode: 1` -> `0` (MultiPass).
  Android stays 1 (that is multiview on Quest, not instancing).
- `Editor/XRProjectSetup.cs`: for Standalone set `OpenXRSettings.RenderMode.MultiPass`, with a comment giving the reason.
- `Editor/EditorStartup.cs` Setup(): if the Standalone OpenXR settings are not MultiPass, set it, SetDirty, SaveAssets (the open Editor
  may still hold the old value in memory). Guard nulls; must be a no-op when already right.
- `QuestSetupTests`: add a test that Standalone is MultiPass; keep the Android one.

## 2. Story panels in the headset (`StoryPanel`, used by Dialogue, Bark, Hint)
- Distance 1.5 m for the dialogue's 2.4 m; scale ALL StoryPanel distances and canvas scales by the same factor 1.5/2.4 so the angular
  size and elevation are unchanged. Must also hold after HintCard/FaithGaugeHud code rewrites scale/position (see below).
- Calm follow in rig space instead of rigid head follow: keep the anchor (position, yaw) local to XROrigin.Origin so walking, teleporting and snap turns
  carry the panel along without lag. Dead zone: do not move while the head is within 20 degrees yaw and 0.15 m of the anchor; once
  exceeded, ease towards the head (rate ~5/s, unscaled time) until within 3 degrees / 0.03 m. First placement and SetVisible(true)
  snap. Put the dead-zone logic in a pure C# model (e.g. Core/PanelFollowModel.cs) with EditMode tests. Panels must never roll.
- Never hidden by the world: in the headset use one shared runtime material made from the graphics' default UI material
  (`new Material(Canvas.GetDefaultCanvasMaterial())`) with `unity_GUIZTestMode` = Always (8) and renderQueue 4000 (SceneFlow's fade at 5000 must still cover it,
  S0's departure fade at 2990 must stay below). Apply to all Graphics in the panel, also ones created later (HintIcon etc.);
  do not leak a material per panel; clean up / survive domain reload off and scene changes.
- Keep the existing raise-above-floor logic.
- HintCard.Follow's S2 branch: head-locked `camera.fieldOfView` based layout is for the flat screen. In the headset use the normal StoryPanel follow
  instead, and make sure it does not overlap the FaithGaugeHud's VR position (read FaithGaugeHud's VR branch; move the hint above it, by elevation).
- FaithGaugeHud VR: same always-on-top treatment, same calm follow feel if it is currently rigid. Do not change gauge logic.
- `Subtitle`: in the headset its canvas must be inactive while it has no text (it is an empty 2.4 m canvas today) and follow like the panels.

## 3. Title (`TitleMenu`, headset only)
Distance 1.6 m and HeadsetScale 0.00095 (about 1.6 x 1.0 m). Keep AboveGround, the 1.5 s settling and FollowHeadset. Use the always-on-top material
too, but the buttons must stay clickable with the controller ray (TrackedDeviceGraphicRaycaster; blocking by 3D colliders must not stop it).

## 4. Wrist quest log (`QuestLog`, headset only)
Show only when the player raises the left wrist to read it: palm normal test passes AND the wrist is within 0.6 m of the head, not lower than
0.45 m below it, AND within 30 degrees of the gaze, held for 0.15 s; hide with hysteresis (40 degrees / 0.7 m / 0.55 m). Never while the dialogue is open.
The 3 s "updated" pop-up must wait (timer paused) until the dialogue closes. Pure static/struct decision function with tests.

## 5. Arm-swing walking on the shore (S0, headset only)
- New pure model `Core/ShoreSwingModel.cs` + runtime component `Shore/ShoreSwingWalk.cs`, added at runtime by ShoreSceneController (no scene edit) when headset.
- Input: speed (any direction, so up/down, front/back and circles all work) of each controller in the XROrigin camera-offset space, so rig movement, eye-height lift and
  teleports do not count. Reject single-frame jumps (> 6 m/s) and lost tracking.
- Start walking only when BOTH hands have had an average speed >= 0.5 m/s over the last 0.35 s; a hand that is holding a ShoreItem or the knot, or is not tracked,
  is excused if the other one averages >= 0.8 m/s. Keep walking while the average stays >= 0.3 m/s (swing end points must not stutter), stop within 0.3 s after the hands stop.
  Never walk while the knot is held.
- Forward speed = clamp(averageSpeed * 1.3, 0.8, 2.4) m/s, smoothed (accelerate ~0.2 s). Direction = head forward on the ground plane, low-pass ~0.15 s.
- Move with `walkArea.Walk(origin, head, delta)` (collision and shore limits) only while `CanExplore`. Make sure the CharacterController / XRI locomotion does not fight it.
- Stick teleport and snap turn stay as they are. Count walked metres towards T0-1 like desktop does (>= 1 m = one move).
- Hint T0-1 in ko and en (VR text only, keep `desktop`): ko "양손 컨트롤러를 위아래로 흔들면 바라보는 쪽으로 걸어요. 오른쪽 스틱으로 방향을 돌리고, 왼쪽 스틱으로 순간이동도 할 수 있어요".
  Keep whatever source script / sync test (DialogueScriptSyncTests) and EDITOR_GUIDE.md consistent.

## 6. Walking on water (S2 `ArmSwingLocomotion`)
Already uses speed in any direction. Only add the same spike rejection (> 6 m/s) and no walking from an untracked hand. Do not change tuning, the gauge/focus rule or desktop keys.
Update T5 text: "양팔을 앞뒤로" -> "양팔을 위아래로" (and en), synced as above.

## 7. Rowing (S1 `SwingRowing`)
- Detect one stroke per swing cycle for front/back AND up/down movement: per hand use the pull velocity v = max(-vz, -vy) style projection in tracking space (towards the body or downwards),
  lightly smoothed (~0.05 s). A stroke fires when the stronger tracked hand exceeds 0.7 m/s and is re-armed only after it fell below 0.25 m/s; keep StrokeRefractorySeconds.
  Continuous swinging at one cycle per beat (1.0 s) must give exactly one stroke per cycle, for front/back, up/down and diagonal paths, at 72 and 90 Hz, amplitude 0.25-0.5 m.
- Put it in a pure model (new file or SwingRowingModel) with those tests. Do not change the rhythm judgment, desktop R key or sounds. Keep existing SwingRowingModel tests valid.
- T1 hint text: "양손 컨트롤러를 앞뒤나 위아래로 흔들어 노를 저으세요." (and en), synced.

## 8. S3 results (`ResultPanel` or whatever builds "Results")
Headset only: dark rounded translucent backdrop behind the whole result block (reuse RoundedPanel/StoryPanel colours), angular size about 45 degrees or less, at ~1.6 m, turned ~28 degrees to the right of the initial
gaze so Jesus stays visible, stays put (world-fixed) and clickable.

## Completion criteria
- Offline compile of Runtime, Editor, EditMode and PlayMode tests with 0 errors (use the method in `.orchestra/verify-task-08d-compile.ps1` or 09a; write output into .orchestra/tmp, delete nothing else).
- Run the pure-model tests outside Unity as in 09a. Report: files changed, decisions, anything not done or not verified.
