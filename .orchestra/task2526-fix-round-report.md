# Tasks 25/26 fix round

Root causes and changes:

- **All seven `ShoreDesktopCargoTests` aiming failures:** the fixture already configured dynamic updates, ignored focus and routed all device input to the Game View. Its `AimAt` helper nevertheless required `Cursor.lockState == Locked` for a one-frame mouse delta to affect `DesktopRig`. That requirement is unreliable in an unfocused `-batchmode -nographics` editor; the reported 25.73/45.10 degree errors are the untouched downward aiming angles. Cargo tests now use the public `DesktopRig.SetLookAngles(yaw, pitch)` API, shared with mouse look and its existing ±80 degree pitch limit. They wait two live frames and retain the <1 degree camera-direction assertion with the rig enabled. This tests cargo targeting without depending on OS cursor capture. Every pickup, load, drop and gated E action still uses injected keyboard events and `DesktopRig.Update`, with explicit E press/release assertions. All existing hull/glow/level-gaze prompts, quest completion, both oars/basket slots, three-second dry footprints/physics, water recovery, look/distance/slot/dialogue gates, failed-ground retention and net reveal assertions remain. Input settings, cursor state, time scale and desktop override restore in teardown's `finally`.

- **`IdleDesktopLaunchKeepsTitleAndFreshOarProgressUntilExplicitStart`:** 1.7 m above the rig/sand is the correct expectation. S0's authored origin y is `0.087899424`; `1.7 - 0.087899424 = 1.6121006`, exactly the failure. XRI's simulator subscribes to `sceneLoaded` before being disabled by desktop attachment. Removing its subscription does not remove a callback from an event invocation already in progress. Its remaining callback calls `RestoreXRSimulationOffsets`, which writes Camera Offset's **world** position (zero), after desktop Awake cleared its **local** offset. `DesktopRig.Start` now clears that local offset again after scene-loaded callbacks. The existing EditMode camera regression reproduces this late world-position write at a translated origin. The idle PlayMode regression retains its original 1.7 m assertion and additionally checks zero tracking offset and 1.7 m above actual sand.

Changed source files:

- `Assets/_Project/Scripts/Flow/DesktopMode.cs`
- `Assets/_Project/Tests/EditMode/PlayerBuildRegressionTests.cs`
- `Assets/_Project/Tests/PlayMode/ShoreDesktopCargoTests.cs`
- `Assets/_Project/Tests/PlayMode/TitleContextPlayTests.cs`

Validation: **Roslyn 0 errors / 0 warnings** across Runtime, Editor, EditMode tests, PlayMode tests, and release/development player Runtime variants. **115 standalone NUnit cases passed, 0 failed.** Final PlayMode source was compiled again after the aiming helper was changed to use both yaw and pitch. All four before/after diffs pass whitespace checks. Reproduction scripts, results, source snapshots and a scope hash audit are in `Temp/Task2526FixCheck/` (`check.ps1`, `Runner.csproj`, `results.json`, `standalone-results.json`, `changed-paths.json`). From the project directory:

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File Temp/Task2526FixCheck/check.ps1
dotnet run --project Temp/Task2526FixCheck/Runner.csproj
```

Unity 6000.6.2f1 batchmode was attempted through `unity test` with `-nographics` and the idle-title test filter. It could not initialize licensing (global licensing mutex/IPC failures and BIOS access denied) and was terminated by the requested 150-second timeout before any tests executed. Evidence: `.orchestra/task2526-before-play.log`. **No fresh Unity test pass is claimed**; the orchestrator must rerun EditMode and PlayMode on the changed source. The supplied v9 XML/log evidence is preserved.

`XRProjectSetup.cs` is byte-identical to its entry snapshot: `ConfigureDesktopPlayer` still sets `InitManagerOnStart = true`. Hash comparison across Scripts, Editor, Tests, ProjectSettings and Packages finds only the four source changes above. No `_preview_copy` or `Builds` edits.

Guidance read: `unity-cli.md`, `build-run-test.md`, `unity-testing/SKILL.md`, and `unity-input-correctness/SKILL.md`. Diagnosis also used the installed XRI `XRInteractionSimulator.cs` / `XRDeviceSimulator.cs`, Core Utils `XROrigin.cs`, and S0's authored origin transform. Unity documents the relevant [focus/input settings](https://docs.unity3d.com/Packages/com.unity.inputsystem@1.19/manual/Settings.html) and [camera floor offset / camera height](https://docs.unity3d.com/Packages/com.unity.xr.core-utils@2.5/api/Unity.XR.CoreUtils.XROrigin.html).
