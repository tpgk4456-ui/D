# Task 09a - seated headset players: bring the eyes up to the authored height

Project: C:/Users/USER/Desktop/과제/VR_project (Unity 6000.6.2f1, URP 17, OpenXR, XRI 3.6).

## Problem (seen live on a Quest 3 over Quest Link)
Every scene is authored for a 1.7 m eye (XROrigin.CameraYOffset = 1.7, RequestedTrackingOriginMode = Floor).
A seated player's measured eye height is about 1.22 m. The view is therefore ~0.5 m too low, and everything placed
relative to the head (StoryPanel dialogue at -20 degrees / 2.4 m, barks, title) sinks into the ground and cannot be read.
Also BodyPoseDetector calibrates in Start(), before the headset pose is live, so StandHeight can be the serialized 1.7 m
and a seated player then counts as ducking / has a wrong CenterX.

## DO NOT launch Unity or the `unity` CLI. The user has the Editor open and is testing. No git commits.
Do not edit .unity, .prefab, .asset, Packages/, or Project Settings. Scenes are editor-owned: this must be runtime-only code.
The tree has many uncommitted changes by others (including today's edits in DesktopMode.cs, TitleMenu.cs,
EditorOnlySimulator.cs): never revert or reformat them; make small targeted edits.

## Implement
1. New pure C# model `Assets/_Project/Scripts/Core/EyeHeightModel.cs` (namespace EyesOnTheLight, no Unity object
   dependencies beyond Mathf/Vector3):
   - Input per tick: dt, head local height (m, tracking space, WITHOUT any lift), head up.y, tracked flag.
   - A measurement is accepted when the head has been tracked, upright (up.y > 0.8), between 0.7 and 2.2 m, and its
     height stayed within a 0.06 m band for 0.6 s. Anything else restarts the window. (A headset lying on a desk,
     often upside-down, or being picked up must not be accepted.)
   - Lift = clamp(target - measured, 0, 0.9): it only ever raises a low (seated/short) player, never lowers a tall one.
     If measured is within 0.12 m of the target, lift = 0.
   - While `allowRemeasure` is true, a new stable height differing by more than 0.15 m from the accepted one replaces it
     (the player sat down or stood up). When false, the accepted value is kept - ducking in S2 must never change it.
2. New runtime component `Assets/_Project/Scripts/Flow/HeadsetEyeHeight.cs`:
   - Added to the XROrigin GameObject by `DesktopMode.Attach` ONLY when desktop mode is not active and
     `DesktopMode.HeadsetAvailable()` is true (never twice on one rig). Handle an XROrigin nested in a root
     (S1's rig is a child of Boat.prefab) the same way the existing desktop loop does.
   - Apply the lift through a NEW Transform inserted at runtime between Camera Offset and its current parent
     ("Eye Height Lift", identity rotation/scale, only local y changes). Do not write Camera Offset's own localPosition:
     XROrigin.MoveOffsetHeight sets it absolutely, and CameraImpactShake and SinkRescueController add to it relatively.
     Head and controllers are both under Camera Offset, so they are lifted together. Check that this reparenting is safe
     for every user of Camera Offset / head.parent / rig children (ArmSwingLocomotion, SinkRescueController, SwingRowing
     trackingSpace, PlayerContext.TrackingSpace, XRI providers and body transformer). If a reference would break, say so
     and choose the smallest safe alternative.
   - Target = origin.CameraYOffset. Apply only if the XROrigin actually runs in Floor mode; in Device mode XROrigin
     already adds CameraYOffset, so use lift 0.
   - Remeasure is allowed only while S0's title is showing (TitleMenu.IsShowing) or when nothing was accepted yet.
   - Keep the accepted height in a static so S1-S3 start at the right height immediately after a scene change; reset it in a
     SubsystemRegistration RuntimeInitializeOnLoadMethod like DesktopMode does.
   - The first lift is applied at once. Later changes glide (about 0.4 s).
   - Once per scene, when the live pose is stable, call BodyPoseDetector.Calibrate() on the rig so StandHeight/CenterX
     use the real tracked pose (real local height, not the lifted one). Never call it while the player is ducking: in
     S1-S3 compare against the carried accepted height (within 0.12 m).
3. Check the hazard code paths with the lift: WaveWall uses worldHead.y, ObstacleJudge lines ~122-142 use the local
   head.y. A seated player with the lift must not be auto-counted as ducking at rest, and must be able to dodge by really
   lowering the head about as far as a standing player does. If ObstacleJudge's local height check is wrong for a lifted
   player, fix it minimally, without changing desktop behaviour or standing (lift 0) results. Do not change tuning numbers.
4. `StoryPanel.Follow`: with a headset (not desktop), keep the panel's bottom edge above the ground: at least 0.1 m above
   the rig floor (XROrigin root y), by raising the whole panel if needed. Account for pivot, size, scale and tilt. Desktop
   and test placement must stay bit-identical.
5. EditMode tests `Assets/_Project/Tests/EditMode/EyeHeightModelTests.cs`: seated 1.22 -> lift 0.48; standing 1.65 -> 0;
   tall 1.9 -> 0; lying on a desk / upside-down rejected; moving head rejected; jitter accepted; remeasure on/off; duck
   with remeasure off keeps the lift; clamp 0.9; untracked resets the window. Add a component test for the inserted
   transform if it can run in EditMode without a headset. Include .meta files with fresh GUIDs for all new files.

## Completion criteria
- Runtime and EditMode test assemblies compile. Compile offline with the csc from
  "C:/Program Files/Unity/Hub/Editor/6000.6.2f1/Editor/Data/DotNetSdk" and the .rsp files in
  Library/Bee/artifacts/1300b0aE.dag (add the new source files, write output outside Assets and Library).
- Run the pure model tests offline if practical.
- Final message, short: files changed, reparenting safety findings, what ObstacleJudge needed, anything unsure.
