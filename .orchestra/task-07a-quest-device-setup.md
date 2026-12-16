# Task 07a — Quest 3 / 3S device testing (APK + Quest Link)

Project: C:/Users/USER/Desktop/과제/VR_project (Unity 6000.6.2f1, URP 17, OpenXR 1.18, meta-openxr 2.6.1, XRI 3.6).

## Goal
The user wants to test the game on a Quest 3/3S, both as an installed APK and through Quest Link from the Editor.
Packages are already installed. Do NOT add the Meta XR (OVR) SDK or change `Packages/`.
The Android module is being installed right now by the conductor.

## DO NOT launch Unity (or the `unity` CLI). You write code only; the conductor runs Unity, tests and the build.
Check APIs by reading `Library/PackageCache/com.unity.xr.*` sources. Do not hand-edit .asset/.unity files under
`Assets/XR`, `Assets/Settings`, `ProjectSettings` — the setup code below must apply those values when run.

## Steps
1. `Assets/_Project/Editor/XRProjectSetup.cs` — extend `Configure()` (keep it idempotent, keep existing behaviour):
   - Android, when the module is installed: failures must THROW with a clear message rather than only warn (a missing
     loader, missing Meta Quest Support or missing controller profile would give a broken APK). When the module is not
     installed keep today's warnings.
   - Enable both `OculusTouchControllerProfile` and `MetaQuestTouchPlusControllerProfile` (Quest 3/3S controllers),
     on Android and Standalone. Meta Quest Support on Android. No AR/passthrough/hand-tracking features.
   - Android OpenXR render mode: single pass instanced (multiview). Standalone keeps its current value.
   - Graphics APIs on Android: Vulkan only, automatic off. Texture compression ASTC. Keep IL2CPP, ARM64, min API 32.
   - Application id for Android: `com.eyesonthelight.vr` (today it is the Unity template id). Product name unchanged.
   - `Assets/Settings/Mobile_RPAsset.asset` (the quality level Android uses): depth texture ON and opaque texture ON
     (the S0 lake, Idyllic Water.shadergraph, samples scene depth and colour; PC_RPAsset has both on), MSAA 4x,
     render scale 1.0. Leave every other value and PC_RPAsset alone.
   - Must not switch the active build target and must not touch scenes.
2. New `Assets/_Project/Editor/BuildQuest.cs`, same style as `BuildWindowsDesktop.cs`:
   - Menu `Eyes on the Light/6. Quest 앱 만들기 (APK)` → `Run()`: release-type build to `Builds/Quest/EyesOnTheLight.apk`.
   - Menu `Eyes on the Light/7. Quest에 설치하고 실행` → development build to `Builds/Quest_Dev/EyesOnTheLight.apk`
     with `BuildOptions.AutoRunPlayer | BuildOptions.Development`.
   - Public `RunDevelopment()`: development build without AutoRun (for batch use).
   - Each calls `XRProjectSetup.Configure()` first, checks enabled scenes and that S0 is first, and throws
     `QUEST_BUILD_FAILED ...` on failure or logs `QUEST_BUILD_COMPLETE <path>`. If the Android module is missing, throw a
     short Korean message saying to add Android Build Support in Unity Hub. APK, not AAB
     (`EditorUserBuildSettings.buildAppBundle = false`). Do not save the user's open scenes without asking.
3. EditMode test `Assets/_Project/Tests/EditMode/QuestSetupTests.cs`: read-only assertions on the saved settings (no
   calls that write assets): Android OpenXR loader assigned and init on start, the three features enabled, Vulkan only,
   ARM64, IL2CPP, app id, min API >= 32, Mobile_RPAsset depth/opaque/MSAA 4/scale 1. `Assert.Ignore` if the Android
   module is missing. Update the test asmdef references if needed.
4. `EDITOR_GUIDE.md`: rewrite the section "헤드셋으로 해 보기" in simple Korean (the user is not technical), with two
   short parts:
   - Quest에 앱 설치: 개발자 모드 켜기 (Meta Horizon 휴대폰 앱, 개발자 계정 필요) → USB-C 연결 → 헤드셋에서
     "USB 디버깅 허용" → 메뉴 7. 설치된 앱은 라이브러리의 "알 수 없는 출처(Unknown sources)"에 있음.
   - PC 연결 (Quest Link): PC에 Meta Horizon Link 앱 설치, OpenXR 런타임을 Meta로 지정, Link 켜기 → 기존 메뉴 체크 → Play.
   Keep the existing controls description. Change nothing else in the guide.

## Completion criteria
Code compiles by inspection against the PackageCache sources; `git diff` touches only the files above (plus .meta files
for new files and the asmdef). The conductor will run `XRProjectSetup.Configure`, EditMode tests and
`BuildQuest.RunDevelopment`. Do not commit. Final message: files changed, and any API you were unsure about.
