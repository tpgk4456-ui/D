# Task 04 handoff

Implemented source only, as required by the Sandbox note. Unity was not launched. The four `.unity` scenes and generated materials/textures/profiles/stages will be created by the orchestrator's successful build invocation.

## Files and menus

- `Assets/_Project/Editor/XriSamples.cs`: imports only missing Starter Assets and XR Interaction Simulator samples (XR Device Simulator fallback). No references to sample assemblies, so the editor assembly compiles before import. Logs `SAMPLES_IMPORTED_RERUN_REQUIRED` before importing, locks reloads while importing both samples, then returns without building. A fresh second invocation checks `Sample.isImported` and proceeds.
- `XRProjectSetup.cs`, menu **Eyes on the Light/1. Configure XR**: configures Standalone and Android XR Management/OpenXR, Oculus Touch, Android Meta Quest Support where the installed modules permit it, Linear color, Android API 32/IL2CPP/ARM64. Does not switch build targets. Missing Android support produces warnings.
- `SceneBuilder.cs`, menu **Eyes on the Light/2. Build All Scenes**: runs `BuildAll.Run`, including the import/rerun boundary and XR setup. Saves all four scenes in the required order, generated placeholder assets, and Build Settings. `SceneBuilder.Build()` is the strict already-imported-samples entry point used by tests. Existing generated assets are updated in place to preserve GUIDs.
- `BuildAll.cs`: batch entry point `EyesOnTheLight.EditorTools.BuildAll.Run`. `BUILD_ALL_COMPLETE` means all scenes were saved.
- `Assets/_Project/Scripts/Flow/EditorOnlySimulator.cs`: extra device guard; the simulator root is also tagged `EditorOnly` for build stripping. Package simulator code is also usable in Standalone players, so an explicit guard is necessary for this task.
- `RescueHandEffect.cs`: persistent `OnRescued` listener shows/hides a hand placeholder relative to the current head.
- Updated TitleMenu, Subtitle, ResultPanel, EndingSequence and StormEvents to serialize generated scene references; title/result buttons rebind their runtime listeners on enable. WeatherController applies its serialized initial storm/calm mode at runtime. These changes prevent duplicate UI or a replacement storm light when reopening a saved scene.
- `SceneBuilderTests.cs`: 10 EditMode cases covering scene order, saved references/assets, missing scripts, locomotion restrictions, boat wiring, saved UI, and idempotent asset GUIDs. Tests never import samples and never call Unity messages through SendMessage.
- Editor and test asmdefs declare the used assembly references.

## Offline dependency

Added only `com.unity.xr.hands` from `file:C:/Program Files/Unity/Hub/Editor/6000.6.2f1/Editor/Data/Resources/PackageManager/Editor/com.unity.xr.hands-1.9.0.tgz` to `Packages/manifest.json`. The simulator sample asmdef unconditionally references GUID `ce522b6ed64c8be4c989a1d26d0e3275`; the bundled package's `Runtime/Unity.XR.Hands.asmdef.meta` confirms this GUID. Shader Graph 17.6.0 is already a resolved URP dependency. No sample folders removed. Unity will resolve/update `packages-lock.json` on launch.

## Verification performed

Source-compiled EyesOnTheLight.Runtime, EyesOnTheLight.Editor and EyesOnTheLight.Tests.EditMode using the installed Unity Roslyn compiler, installed Unity/package DLLs and each asmdef's declared references: no compiler errors or warnings. This does not execute Unity, import samples, save scenes or run EditMode tests. Compiler outputs are under ignored `Temp/Task04SourceCheck`.

Checked the installed sources for XR Management 4.7.0, OpenXR 1.18.0, Meta OpenXR 2.6.1 and XRI 3.6.0. Read XRI documentation `Documentation~/samples-starter-assets.md` and `Documentation~/samples-xr-interaction-simulator.md`, the actual sample prefabs and asmdefs, ControllerInputActionManager, locomotion/input reader APIs, simulator lifecycle code, XRGeneralSettingsPerBuildTarget, XRPackageMetadataStore.AssignLoader, OpenXR settings/FeatureHelpers and Meta Quest feature-set sources.

## Orchestrator commands (PowerShell)

Run with no other Unity process holding this project. Do not delete lock files.

```powershell
& "C:/Program Files/Unity/Hub/Editor/6000.6.2f1/Editor/Unity.exe" -batchmode -nographics -quit -projectPath "C:/Users/USER/orchestra-test/vr_project/EyesOnTheLight" -executeMethod EyesOnTheLight.EditorTools.BuildAll.Run -logFile "C:/Users/USER/orchestra-test/vr_project/EyesOnTheLight/.orchestra/unity-build.log"
```

If this logs `SAMPLES_IMPORTED_RERUN_REQUIRED`, run exactly that command again in a **new Unity process**. The next run must log `BUILD_ALL_COMPLETE`. Imported scripts may trigger a domain reload; no automatic continuation is assumed. A later invocation safely repairs a partial import by importing only missing samples.

Then run the full Task 01 EditMode command, **without `-quit`**:

```powershell
& "C:/Program Files/Unity/Hub/Editor/6000.6.2f1/Editor/Unity.exe" -batchmode -nographics -projectPath "C:/Users/USER/orchestra-test/vr_project/EyesOnTheLight" -runTests -testPlatform EditMode -testResults "C:/Users/USER/orchestra-test/vr_project/EyesOnTheLight/TestResults-EditMode.xml" -logFile "C:/Users/USER/orchestra-test/vr_project/EyesOnTheLight/.orchestra/unity-test.log"
```

Check both process exit codes, the logs for `error CS`/builder exceptions and the test XML for zero failures. Unity/EditMode pass counts are pending the orchestrator; PlayMode was not run.

## Manual setup and controls

1. For a Quest device build, install Unity 6000.6.2f1 Android Build Support (SDK/NDK/OpenJDK) and rerun **1. Configure XR** or `BuildAll.Run`. Without the module, OpenXR's own API may refuse to create Android feature settings. Verify Oculus Touch Controller Profile and Meta Quest Support after rerunning; desktop scene generation remains available on this installation.
2. To replace sky placeholders after the final rebuild, assign each real equirectangular image to `_BaseMap` / Base Map in the clearly named `Assets/_Project/Generated/S* - Equirectangular Replacement.mat` material. Rebuilding deliberately regenerates placeholder materials.
3. No narration/wind/creak clips or Korean font assets were supplied. For finished Korean text, assign a redistributable Korean font to the generated uGUI Text components (LegacyRuntime.ttf may lack Hangul). Optional audio clips can be assigned to narration/wind/creak AudioSources and their component fields. These are presentation replacements; gameplay uses the placeholders.

Open S0 and enter Play using the sample simulator controls. Existing debug shortcuts: Enter starts, R rows, L chooses the revealed boat light, Space supplies arm swing while looking away from the S2 light, C calibrates standing pose. Controller trigger rays operate UI and select the approaching light; the sample near interactors retain oar grabbing. S2 uses arm swing with all starter locomotion providers disabled. SceneFlow is serialized only in S0 and persists across the sequence.
