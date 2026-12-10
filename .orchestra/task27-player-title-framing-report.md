# Task 27 — title framing and player presentation

Reviewed and completed the interrupted changes. Product/test changes are confined to `Scripts/Flow/{DesktopMode,SceneFlow,TitleMenu,PlayerSmokeRun}.cs`, `Tests/EditMode/PlayerBuildRegressionTests.cs`, and `Tests/PlayMode/TitleContextPlayTests.cs`, all under `Assets/_Project`. Other agents' code, `_preview_copy`, and `Builds` were not edited. The Windows build setup still specifies `InitManagerOnStart = true` for Quest Link; desktop fallback changes only its own camera.

- **Framing:** desktop fallback previously left the camera's projection/viewport unclaimed, while title placement used a fixed world size and stopped following after 1.5 seconds. It now disables URP XR rendering on the desktop camera, restores perspective FOV 60 and the full viewport, resets aspect/projection/view overrides, and refits/recentres the title in `LateUpdate`. Tests cover 16:9, 16:10, ultrawide and small targets, both languages, stale physical/orthographic/asymmetric camera state, and late pose/aspect changes. These are source defects corrected; reproducing the precise supplied player capture still requires the rebuilt player.
- **Dimming:** a stuck startup fade is not established by the evidence: the existing startup alpha was zero and the fade mesh was disabled. Direct loads now explicitly clear residual alpha, and diagnostics expose both alpha and mesh visibility. No exposure or shader changes were justified. Fresh GPU readback versus a desktop screenshot is still needed to distinguish rendered dimming from presentation/capture dimming.
- **Smoke:** readiness comes from the main camera's URP render callback, checks the current full backbuffer viewport, panel/button corners and centre, both fades, and untouched S0/cargo state. End-of-frame readback checks a gold Start-button sample at readiness and again at the deadline; the final PNG is saved beside `-logFile`, including when readiness fails. No screen settings or preferences are changed. The removed build guard is restored more strictly: **all smoke lifecycle callbacks and readback code are compiled only with `DEVELOPMENT_BUILD && !UNITY_EDITOR`**. Installation also requires explicit `-smoketest` or the existing `-autoquit` option. Pure test helpers remain available everywhere.

Validation: **Roslyn 0 errors / 0 warnings** for Runtime, Editor, EditMode tests, PlayMode tests, release/development player Runtime, and Runtime with both editor and development defines. **117 standalone NUnit cases passed, 0 failed.** Compiled-metadata checks pass for Editor, Editor+Development, Release, and Development: only Development contains smoke callbacks. All six source diffs pass whitespace checks. Unity EditMode/PlayMode execution and actual player rendering remain with the orchestrator; no native Unity result is claimed.

Reproduce validation from the Unity project directory:

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File Temp/Task27SourceCheck/check.ps1
dotnet run --project Temp/Task27SourceCheck/Runner.csproj --configuration Release --verbosity quiet --ignore-failed-sources
```

Results: `Temp/Task27SourceCheck/{results,standalone-results,smoke-lifecycle-gates}.json`.

Orchestrator: rebuild scenes, run both Unity suites, and build release and development Windows players with XR startup enabled. Run the development smoke with a real graphics device and no `-screen-*` arguments:

```text
Builds\Windows_Dev\EyesOnTheLight.exe -desktop -smoketest -autoquit 20 -logFile .orchestra\task27-player-smoke.log
```

Require exit code 0, `SMOKE_TITLE_VISIBLE`, and `SMOKE_PASS`; inspect `task27-player-smoke-frame.png` and compare it with a fresh release-player desktop screenshot after startup settles. Also check resizing across the target aspects. Release players contain no smoke installer, even when these flags are supplied.

Guidance consulted: Unity `using-unity`, `create-ui`/uGUI, `unity-cli`, and `unity-testing`; installed uGUI Canvas/multiple-resolution/RectTransform documentation and URP camera-layout source. Unity documents automatic aspect restoration in [ResetAspect](https://docs.unity.com/en-us/engine/6000.6/script-reference/unityengine/camera/resetaspect), screen versus texture output in [targetTexture](https://docs.unity.com/en-us/engine/6000.6/script-reference/unityengine/camera/targettexture), and GPU pixel capture in [ReadPixels](https://docs.unity.com/en-us/engine/6000.6/script-reference/unityengine/texture2d/readpixels).
