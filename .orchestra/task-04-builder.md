# Task 04 — XR setup + scene builder (Eyes on the Light)

Builds on Tasks 01–03 (Assets/_Project/Scripts). Read the code first. Goal: one editor menu command builds all 4 playable scenes with placeholder geometry, so the game can be played end-to-end in the Editor with the XR simulator and on Quest.

## 1. Import XRI samples (editor script, idempotent)
- Import XR Interaction Toolkit 3.6.0 samples "Starter Assets" and "XR Interaction Simulator" (if that sample name is not found, use "XR Device Simulator") via `UnityEditor.PackageManager.UI.Sample.FindByPackage("com.unity.xr.interaction.toolkit", "")` → `Import(Sample.ImportOptions.HideImportWindow | OverridePreviousImports)` only if not already imported. Samples land in Assets/Samples/XR Interaction Toolkit/3.6.0/... Sample sources for reference: Library/PackageCache/com.unity.xr.interaction.toolkit@*/Samples~.
- Starter Assets may require XR Hands / Shader Graph dependencies; if import causes compile errors, fix by adding only required bundled packages to Packages/manifest.json (bundled tgz versions available offline under "C:/Program Files/Unity/Hub/Editor/6000.6.2f1/Editor/Data/Resources/PackageManager/Editor/", e.g. com.unity.xr.hands-1.9.0) — or remove the problematic sample sub-folder. Report what you did.

## 2. XR project settings (editor script `XRProjectSetup`, menu `Eyes on the Light/1. Configure XR`)
- XR Plug-in Management: OpenXR loader enabled for Standalone and Android build target groups (use `XRGeneralSettingsPerBuildTarget` / `XRPackageMetadataStore.AssignLoader`).
- OpenXR features: enable "Oculus Touch Controller Profile" interaction profile on both; on Android enable Meta Quest support feature (com.unity.xr.meta-openxr / OpenXR Meta Quest feature if present). Don't fail if Android build support module is not installed (it is NOT installed on this machine) — just configure settings that can be configured and log a warning.
- Player settings: color space Linear, Android min API 32 if possible, scripting backend IL2CPP + ARM64 for Android (guard calls).

## 3. Scene builder (menu `Eyes on the Light/2. Build All Scenes`), file `Assets/_Project/Editor/SceneBuilder.cs`, editor asmdef `EyesOnTheLight.Editor`
Creates/overwrites `Assets/_Project/Scenes/S0_Lakeshore.unity`, `S1_Boat.unity`, `S2_WalkOnWater.unity`, `S3_ReachJesus.unity` and sets them as Build Settings scenes in that order.
Every scene:
- XR rig: instantiate Starter Assets "XR Origin (XR Rig)" prefab (find by name under Assets/Samples). Add HeadHitbox, BodyPoseDetector, (S2) WindUpGauge, FearLookDetector, ArmSwingLocomotion, SinkRescueController wired to the rig's Main Camera and Left/Right controller transforms. Disable the starter-asset continuous move / teleport / snap-turn providers in S1 and S2 (player walks only by arm swing in S2; stands in boat in S1); keep ray interactors for UI.
- XR simulator prefab from the imported simulator sample, added only in Editor (keep it in the scene; it self-disables on device in XRI 3 — verify, otherwise add a small script that destroys it when `!Application.isEditor`).
- SceneFlow object (only in S0, it persists), Subtitle, WeatherController, directional light, URP global Volume.
- 360 sky: a large inverted sphere (radius 500) with an Unlit material (`Universal Render Pipeline/Unlit`, Render Face Both / cull off) and a placeholder procedural gradient Texture2D generated and saved as asset (day blue for S0, dark storm for S1/S2, dawn orange for S3). Leave a clearly named material slot so real equirectangular images can replace it.
- Water: large plane (200×200) with a dark blue Lit material; simple vertex-wave script optional (keep cheap).
S0: shore ground, title canvas with 시작 button (TitleMenu), subtitle.
S1: boat (box hull + mast + SwingingBoom with moving boom part), 2 DiscipleRower NPCs, 2 Oars (XRGrabInteractable) at player's sides, BoatRocker on boat root with rig parented inside boat, StormEvents + light object far away, rain particles.
S2: player starts at origin on water (rig y such that feet at water level), light target (emissive sphere + point light + tall glowing capsule as Jesus silhouette) 60 m ahead, ObstacleSpawner configured with DefaultStageFactory, WalkOnWaterDirector, a "hand of light" placeholder object toggled by SinkRescueController.OnRescued, URP Volume for sinking (Color Adjustments blue tint + Vignette) wired to SinkRescueController.
S3: calm water, dawn sky, Jesus silhouette in front reaching hand, EndingSequence + ResultPanel.

## 4. Smoke tests
- EditMode test `SceneBuilderTests`: runs the builder (or a static Build method) and asserts the 4 scene files exist and Build Settings contains them in order; open S2 and assert required components exist and references are non-null.
- PlayMode is optional; skip if too slow.

## Done when
1. Run the builder in batch mode: `"C:/Program Files/Unity/Hub/Editor/6000.6.2f1/Editor/Unity.exe" -batchmode -nographics -quit -projectPath "C:/Users/USER/orchestra-test/vr_project/EyesOnTheLight" -executeMethod EyesOnTheLight.EditorTools.BuildAll.Run -logFile "C:/Users/USER/orchestra-test/vr_project/EyesOnTheLight/.orchestra/unity-build.log"` (create `BuildAll.Run` that calls XR setup then scene builder). Log has no `error CS` and no exceptions from the builder.
2. EditMode tests pass with the Task 01 test command (0 failures).
3. Short summary: files, what the menu does, anything that needs manual setup in the Editor (list precisely).

## Sandbox note
Unity cannot run inside your sandbox (no license). Do not keep retrying the Unity command. Write code carefully so it compiles; the orchestrator (Claude) runs Unity outside the sandbox and will send back any compile errors or test failures. In EditMode tests never use SendMessage to call Unity messages; call public methods instead.
