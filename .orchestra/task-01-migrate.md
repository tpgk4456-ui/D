# Task 01 — Migrate "Eyes on the Light" game into this Unity project

## Goal
Copy the existing VR game from the SOURCE project into this TARGET project so the target compiles and contains everything the game needs. Do NOT change any game logic in this task.

- SOURCE (read only, do not modify anything there): `C:/Users/USER/orchestra-test/vr_project/EyesOnTheLight`
- TARGET (this workspace): `C:/Users/USER/Desktop/과제/VR_project`
- Both use Unity 6000.6.2f1. Unity is closed; do NOT launch Unity yourself (the orchestrator runs it afterwards).

## Must keep in TARGET (never delete or overwrite)
- `Assets/Idyllic Fantasy Nature/` and its `.meta` (Asset Store package, already imported; `Shader/Vegetation.shadergraph` was hand-patched).
- `Library/`, `Logs/`, `UserSettings/`, `Temp/` — do not touch.

## Steps
1. Copy these folders/files from SOURCE `Assets/` into TARGET `Assets/`, including every `.meta` file (GUIDs must be preserved exactly — copy bytes, do not regenerate):
   - `_Project/` (+ `_Project.meta`)
   - `Samples/` (+ `.meta`)
   - `XR/`, `XRI/`, `CompositionLayers/` (+ their `.meta`). Skip the empty `XR 1` folder and `XR 1.meta`.
   - `Settings/` — overwrite TARGET files of the same name with the SOURCE versions (GUIDs are identical in both projects). Do not delete extra TARGET-only files.
   - `InputSystem_Actions.inputactions` (+ `.meta`) — overwrite.
   Leave TARGET's `Scenes/SampleScene.unity`, `Readme.asset`, `TutorialInfo/` as they are.
2. `Packages/manifest.json`: start from TARGET's file and ADD every dependency present in SOURCE but missing in TARGET (e.g. `com.unity.xr.interaction.toolkit` 3.6.0, `com.unity.xr.hands` 1.9.0, `com.unity.xr.management` 4.7.0, `com.unity.xr.meta-openxr` 2.6.1, `com.unity.xr.openxr` 1.18.0, and any others such as test-framework/timeline/ugui/inputsystem if missing). Where both have a package, keep TARGET's version (TARGET uses URP 17.7.0 — keep it). Also copy any `testables` / `scopedRegistries` blocks from SOURCE if present. Result must be valid JSON. Delete TARGET `Packages/packages-lock.json` so Unity re-resolves.
3. `ProjectSettings/`: copy these from SOURCE, overwriting TARGET: `EditorBuildSettings.asset`, `TagManager.asset`, `ProjectSettings.asset`, `XRSettings.asset`, `InputManager.asset`, `QualitySettings.asset`, `GraphicsSettings.asset`, `DynamicsManager.asset`, `TimeManager.asset`, `AudioManager.asset`, `URPProjectSettings.asset`, `ShaderGraphSettings.asset`, `PackageManagerSettings.asset`, `EditorSettings.asset`. Do NOT copy `ProjectVersion.txt`. If SOURCE has any XR Plug-in Management settings stored under `Assets/XR/` they are covered by step 1.
   In TARGET `ProjectSettings/ProjectSettings.asset`, keep `productName` from SOURCE (the game name) — that is fine.
4. Copy SOURCE `PLAY_GUIDE.md` is NOT needed. Copy SOURCE `.gitignore` to TARGET root as `.gitignore`, then append these lines:
   ```
   # Asset Store package — license forbids redistributing source; re-import locally
   /Assets/Idyllic Fantasy Nature/
   /Assets/Idyllic Fantasy Nature.meta
   /.orchestra/*.log
   ```
5. Search the copied C# under `Assets/_Project` (especially `Editor/` and `Tests/`) for hard-coded absolute paths that point at the SOURCE project (`orchestra-test`, `EyesOnTheLight` folder paths). Report each one in your summary; only change a path if it is an absolute filesystem path to the SOURCE folder — replace it with a project-relative path (`Application.dataPath`/`Directory.GetCurrentDirectory()` based). Do not rename namespaces or assemblies.

## Done criteria (check them yourself with shell commands and report results)
- `diff -rq` (or equivalent) between SOURCE `Assets/_Project` and TARGET `Assets/_Project` shows no differences except intentional path fixes from step 5.
- Every file under TARGET `Assets/_Project`, `Assets/Samples`, `Assets/XR`, `Assets/XRI` has a matching `.meta`.
- `Packages/manifest.json` parses as JSON and contains the XR packages listed above plus URP 17.7.0.
- `Assets/Idyllic Fantasy Nature/Shader/Vegetation.shadergraph` is unchanged (still contains `"m_KeywordDefinition": 2` twice).
- Write a short summary (what was copied, manifest diff, path fixes found) as your final message.
