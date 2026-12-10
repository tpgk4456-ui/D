# Task 01 — Scene 2 core mechanics (Eyes on the Light, Unity 6 VR)

Project: Unity 6000.6.2f1, URP, XR Interaction Toolkit 3.6.0, OpenXR 1.18, Input System 1.20 (already installed).
Game: player walks on water toward a light (Jesus). Design doc (Korean): ../Eyes_on_the_Light_proposal_source.html — read section "Scene 2" and "5. 기술 구현".
Do NOT build scenes or prefabs in this task. Scripts + tests only.

## Folder / assemblies
- Runtime scripts: `Assets/_Project/Scripts/Core/` with asmdef `EyesOnTheLight.Runtime` (references: Unity.InputSystem, Unity.XR.CoreUtils, Unity.XR.Interaction.Toolkit, Unity.RenderPipelines.Core.Runtime, Unity.RenderPipelines.Universal.Runtime). Namespace `EyesOnTheLight`.
- EditMode tests: `Assets/_Project/Tests/EditMode/` with asmdef `EyesOnTheLight.Tests.EditMode` (Editor platform only, references EyesOnTheLight.Runtime, UnityEngine.TestRunner, UnityEditor.TestRunner, nunit.framework.dll as precompiled reference, defineConstraints UNITY_INCLUDE_TESTS).
- Put game rules in plain C# classes (no MonoBehaviour) so they are unit-testable; MonoBehaviours are thin wrappers.

## Rules to implement
1. `WindUpModel` (plain C#): spring 0..1, start 1.
   - `Tick(float dt, bool focused, bool fearLook)`: focused → spring += dt / windTime (windTime 2s); not focused → spring -= dt / holdTime (holdTime 8s), ×2 when fearLook. Clamp 0..1.
   - `Hit(float amount)` subtracts (clamped). `IsEmpty` when spring <= 0.
   - Invulnerability: after a Hit, further Hit calls are ignored for 1s (track via Tick time).
2. `WindUpGauge` MonoBehaviour: fields head, lightTarget, focusAngle=15. Each Update computes focused = Vector3.Angle(head.forward, dirToLight) < focusAngle; reads `FearLookDetector` (optional) for fearLook; ticks the model. Exposes Spring, IsFocused, IsEmpty, Hit(float), UnityEvents OnEmpty, OnHit.
3. `FearLookDetector`: fearLook = head pitch looking down more than 45°, OR angle between head.forward and any active lightning point registered via `RegisterThreat(Transform)/UnregisterThreat` is < 25°.
4. `BodyPoseModel` (plain C#) + `BodyPoseDetector` MonoBehaviour: calibrate standHeight and centerX from head localPosition (method `Calibrate()`, called on Start and when a calibration input is pressed). IsDucking = y < standHeight*0.8. LeanX = x - centerX; IsLeaningLeft/Right when |LeanX| > 0.25.
5. `ArmSwingModel` (plain C#) + `ArmSwingLocomotion` MonoBehaviour:
   - Swing speed = average of left/right hand speeds computed from position deltas of hand Transforms (works with XR Device Simulator). Ignore speeds below 0.3 m/s deadzone; smooth with simple exponential smoothing.
   - Move direction = head.forward projected on horizontal plane.
   - Moves the XR Origin root (CharacterController if present, else transform) by dir * swing * walkScale(1.2) * dt.
   - Movement allowed only when gauge NOT focused AND spring > 0 AND not sinking.
   - Editor/debug fallback: while a configurable Input System key (default Keyboard Space) is held, treat swing as 1.5 m/s. Gate behind a bool `allowKeyboardDebug` (default true).
6. `SinkRescueController` MonoBehaviour (state machine Walking → Sinking → Rescuing → Walking):
   - When gauge IsEmpty: Sinking — lower the XR Origin's camera offset y by up to 1.2 m at 0.4 m/s; set an optional URP `Volume` weight 0→1 proportional to depth.
   - While Sinking, if gauge.IsFocused: Rescuing — over 1.5 s raise back to 0 offset, move origin back 1.5 m (opposite of direction toward light, horizontal), set spring to 0.5, fire UnityEvent OnRescued (for the "hand of light" effect later), count rescues (public RescueCount).
   - If depth reaches max, keep waiting (no game over).
   - Pure state transition logic in a testable plain class `SinkRescueModel`.
7. `HeadHitbox`: kinematic Rigidbody + CapsuleCollider (trigger, radius 0.2, height 0.5) that follows head position each FixedUpdate. Interface `IObstacle { void OnHeadHit(HeadHitbox hitbox); }` — when trigger enters a collider with an IObstacle component, call it. (Obstacles come in the next task.)

## Tests (EditMode, NUnit)
Cover at least: WindUpModel winds full in 2s, unwinds empty in 8s, fear doubles unwind, Hit + 1s invulnerability, clamping; BodyPoseModel duck/lean thresholds after calibration; ArmSwingModel deadzone and no movement when focused/empty/sinking; SinkRescueModel transitions and rescue count and spring reset to 0.5.

## Done when
1. Compile passes and all EditMode tests pass with:
   `"C:/Program Files/Unity/Hub/Editor/6000.6.2f1/Editor/Unity.exe" -batchmode -nographics -projectPath "C:/Users/USER/orchestra-test/vr_project/EyesOnTheLight" -runTests -testPlatform EditMode -testResults "C:/Users/USER/orchestra-test/vr_project/EyesOnTheLight/TestResults-EditMode.xml" -logFile "C:/Users/USER/orchestra-test/vr_project/EyesOnTheLight/.orchestra/unity-test.log"`
   (do NOT pass -quit with -runTests). Check the XML for failures and the log for `error CS`.
2. If Unity is already running on this project the command fails with a lock error — report it instead of deleting lock files.
3. Write a short summary at the end: files created, test count/pass, any deviations.
