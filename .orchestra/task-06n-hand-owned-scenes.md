# Task 06n — Hand-owned scenes: the user edits S0–S3 in the Unity Editor

Project: C:/Users/USER/Desktop/과제/VR_project (Unity 6000.6.2f1, URP 17, XRI). Runs after 06m.

## User request (Korean): "지금 현재 씬 작업한 거랑 코드 등을 유니티 프로젝트로 구성해줘. 내가 에디터로 편집 가능하게"
User decision: ALL scenes become editor-owned. Today the scenes S0_Lakeshore, S1_Boat, S2_WalkOnWater, S3_ReachJesus
are regenerated from scratch by `EyesOnTheLight.EditorTools.BuildAll.Run` / `SceneBuilder.Build()` (menu
"Eyes on the Light/2. Build All Scenes"), and many EditMode tests call the builder and SAVE the scenes, so any hand edit
in the Editor is destroyed by the next build or test run. Only the S0 background (`Art/Backgrounds/S0_Background.prefab`
+ `Art/Terrain/S0_TerrainData.asset`, 06l) is hand-owned today. After this task the saved `.unity` files (and the
prefabs/assets they reference) are the source of truth; code only provides runtime behaviour.

## Steps
1. **Final generation.** Run BuildAll once (with all work through 06m), restore nothing else, then run the full test
   suite and snapshots on the CURRENT design to record a baseline (`.orchestra/06n-baseline-*`). From here on, scenes
   are never regenerated automatically.
2. **Make every scene asset a real, persistent asset.** Check that everything the saved scenes reference is saved in
   the project (no in-memory materials/meshes/textures/profiles, no missing references after a fresh Editor import):
   scan each scene for missing references / `null` materials / missing scripts and fix by saving assets.
   Move the generated assets the scenes use out of the "regenerated" mindset: keep paths/GUIDs stable (do NOT rename
   or move files if it would change GUIDs; leaving them in `Generated/` is fine) but nothing may delete/overwrite them.
3. **Prefabs for the parts the user is likely to edit,** so edits are easy and shared: per-scene environment/background
   roots (S1, S2, S3 like S0's `S0_Background.prefab`: sea, sky, lights, decor, islands/props), the boat, the Jesus /
   disciple characters, the light pillar, the title menu / HUD canvases. Put them in `Assets/_Project/Prefabs/<Scene>/`.
   Convert the existing scene objects to prefab instances in place (positions/refs unchanged, components and serialized
   values identical; wire references between objects must still work). Runtime-spawned things (obstacles via
   `ObstacleFactory` + `ObstacleArt`) stay as they are but must remain tunable from assets in the Inspector.
4. **Disarm the generator.** `SceneBuilder.Build()` / `BuildAll.Run()` must never save over the hand-owned scenes:
   - Remove the "2. Build All Scenes" menu item from the normal menu; if kept at all, move it under
     "Eyes on the Light/고급/코드로 장면 다시 만들기 (손 편집 덮어씀)" with a strong confirmation dialog, and make it
     write to a separate folder (`Assets/_Project/Scenes/Regenerated/`) instead of the real scenes.
   - The S0 background regeneration menu (`SceneBuilder.Terrain.cs`) gets the same confirmation treatment.
   - `SceneSnapshot.Run` must open the saved scenes, never rebuild them.
   - Keep `XRProjectSetup` / `EditorStartup` behaviour (title scene start, PC headset toggle).
5. **Tests stop rebuilding scenes.** Every EditMode/PlayMode test that calls `SceneBuilder.Build`/`BuildAll.Run` or
   saves a scene must instead open the saved scene read-only (`EditorSceneManager.OpenScene` without saving) and
   assert on it, or build into a temporary scene that is never saved. Keep the intent of every assertion (gameplay
   numbers, judged dimensions, references, materials). Add a guard test: running the whole suite leaves the four
   scene files and the prefabs byte-identical (hash before/after in the test run, or a script check you run).
   Tests that only verified "the builder produces X" and cannot be expressed on the saved scene may be retired —
   list them in the summary with the reason.
6. **Short Korean guide for the user** `EDITOR_GUIDE.md` at the project root (simple words, the user is not technical):
   how to open the project in Unity Hub (Unity 6000.6.2f1), which menu opens which scene, how to play on PC
   (desktop keys) and with a headset, which prefab to open to change each scene's background/boat/characters, what not
   to touch (`Assets/Idyllic Fantasy Nature/`, `Packages/`), and "save the scene with Ctrl+S". Keep it to one page.

## Rules
Make `.orchestra/run-06n.sh` from `.orchestra/run-06m.sh` (or run-06i3.sh) with prefix `06n-`. ONE Unity process at a
time (wait if one is running); kill Unity if its log stalls for 15 minutes. `Assets/Idyllic Fantasy Nature/` and
`Art/Terrain` byte-identical. Do not change gameplay, numbers or visuals: the final snapshots must match the step-1
baseline snapshots (compare images; tiny noise from animated water is fine). Do not commit.

## Completion criteria
1. Fresh check: delete `Library/` is NOT required; instead close Unity, then open each scene in batch mode and report 0
   missing references / missing scripts.
2. EditMode 0 failed; graphics-dependent tests 0 failed; PlayMode 0 failed.
3. The four `.unity` files and the new prefabs are byte-identical before and after the full test run (prove with hashes).
4. Snapshots (from the saved scenes) match the baseline; copy a side-by-side to `.orchestra/06n-compare.png`.
5. `EDITOR_GUIDE.md` written. Write `.orchestra/task-06n-summary.log` (prefabs made, tests changed/retired, hashes,
   test counts) and give the same as your final message.
