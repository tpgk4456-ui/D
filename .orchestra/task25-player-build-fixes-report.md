# Task 25 — player startup and build fixes

Read `player-run1.log` and visually inspected `player-run1.png`. Changes are confined to the source project; no `_preview_copy`, `Builds/`, scene, terrain, mesh, expression, localization-table, or existing test edits beyond adding a regression to `TitleContextPlayTests`.

Source findings, one per symptom:

- **Fade exception:** confirmed by the log. URP Unlit was looked up only at runtime and stripped. `XRProjectSetup.EnsureRuntimeShaders` now retains URP Unlit/Lit and all three project shaders without removing existing entries. Configure XR, direct SceneBuilder builds, and direct Windows builds all run it. Runtime material creation checks for missing shaders: Lit falls back to Unlit; unavailable visuals are skipped safely, including both transition fades. No runtime shader lookup throws on a null result.
- **Missing title:** the exception escaped Unity's scene-loaded callback; the original callback contained only stats reset and fade attachment, with no explicit desktop/title recovery. Desktop registration happened after the first scene load. Registration now precedes scene loading, and SceneFlow independently attempts fade, desktop and title setup. Title initialization explicitly restores visibility, placement, cursor and fade-in; invisible buttons cannot accept launch-time input. The source has no automatic idle call to `BeginPreparation`; the exact no-input title bypass in the supplied run cannot be established without executing that player. An 18-second idle PlayMode regression and the built-player smoke check cover it instead of assuming the exception explains everything.
- **Q1 at 1/2:** independent source defect: sockets accepted untouched oars as soon as exploration unlocked, allowing overlapping long colliders to auto-load them. Oar sockets now require a real desktop/XR pickup first. Quest models are fresh, non-serialized instances; PlayerPrefs stores only language. Language preferences are preserved. Basket socket behavior is unchanged.
- **Camera/dialogue framing:** desktop eye placement did not clear the XR camera offset or stop later XR initialization; device-origin fallback can therefore add another eye-height offset. Desktop now owns that offset and starts level, preserving the authored origin position/yaw. Story panels previously followed only smoothed world yaw, so mouse pitch/turns could put them below/beside the view; desktop panels now follow the actual camera immediately. VR's existing horizon-relative follow remains intact.

Changed source files (under `Assets/_Project`):

- `Editor/XRProjectSetup.cs`, `Editor/SceneBuilder.cs`, `Editor/BuildWindowsDesktop.cs`.
- `Scripts/Flow/SceneFlow.cs`, `DesktopMode.cs`, `TitleMenu.cs`; new `RuntimeMaterials.cs` and `PlayerSmokeRun.cs` plus metadata.
- `Scripts/Boat/StormEvents.cs`, `Scripts/Obstacles/ObstacleFactory.cs`, `Scripts/Shore/ShoreSceneController.cs`, `ShoreItem.cs`, `ShoreSocket.cs`, `Scripts/Story/StoryPanel.cs`.
- New `Tests/EditMode/PlayerBuildRegressionTests.cs` plus metadata; added idle-launch regression in `Tests/PlayMode/TitleContextPlayTests.cs`.

Validation in this sandbox: **Roslyn 0 errors / 0 warnings** for Runtime, Editor, EditMode tests and PlayMode tests, and separate non-editor release/development Runtime compilations. **115 standalone NUnit cases passed, 0 failed**, including the prior model/geometry suites, desktop selection and smoke argument parsing. Reproducible commands and results are in `Temp/Task25SourceCheck/` (`check.ps1`, `Runner.csproj`, `results.json`, player compile logs, `standalone-results.json`). `git diff --check` passes. Unity compilation/import, EditMode/PlayMode execution, rebuilt-player graphics and screenshots remain for the orchestrator, as required by the brief.

Orchestrator: run `BuildAll.Run` first (honor an import-only rerun), both Unity test suites, then `EyesOnTheLight.EditorTools.BuildWindowsDesktop.RunDevelopment`. The direct Windows build also enforces shader retention, disables automatic OpenXR startup for this desktop test build regardless of EditorPrefs, and requires S0 first in the scene list.

From the Unity project directory, run the rebuilt **development** player:

```text
Builds\Windows_Dev\EyesOnTheLight.exe -desktop -smoketest -autoquit 20 -screen-width 1280 -screen-height 720 -screen-fullscreen 0 -logFile .orchestra\player-smoke.log
```

Wait for the process to exit. Success requires **exit code 0** and `SMOKE_SCENE_LOADED S0_Lakeshore`, `SMOKE_TITLE_VISIBLE`, `SMOKE_PASS` in the log, with no error/exception. Title readiness checks fade alpha, all menu/button corners inside the camera viewport, active/interactable buttons, no begun preparation and zero oars; it checks idle title/quest state again at the deadline. A failed check or logged error produces `SMOKE_FAIL` and exit code 1. `-smoketest` defaults to 20 seconds; `-autoquit <seconds>` also works independently. These options install no runner in release builds or editor test sessions. Keep a real graphics device: omit `-nographics`; background execution is enabled by the helper. With PowerShell automation, use `Start-Process -Wait -PassThru -WindowStyle Hidden` and inspect the returned process's `ExitCode`.

Guidance consulted: Unity's `using-unity`, `unity-cli`, existing XR/UI guidance and `unity-testing`; the installed `XROrigin.cs` fallback/initialization implementation; [Unity GraphicsSettings API](https://docs.unity.com/en-us/engine/6000.3/script-reference/unityengine/rendering/graphicssettings) and [XRSettings.isDeviceActive API](https://docs.unity.com/en-us/engine/6000.3/script-reference/unityengine/xr/xrsettings/isdeviceactive).
