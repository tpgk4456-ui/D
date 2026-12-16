# Common rules for tasks 08a, 08b, 08c

Project: C:/Users/USER/Desktop/과제/VR_project (Unity 6000.6.2f1, URP 17, OpenXR + XRI). Runs on PC desktop mode AND on
Quest 3 / 3S (Android, Vulkan, single pass multiview), so every shader needs the stereo/instancing macros and must be cheap.

- Three agents work AT THE SAME TIME in this folder. Edit only the files your task owns. For shared files
  (`Localization.cs`, `SceneBuilderTests.cs`, `SceneSnapshot.cs`, `EDITOR_GUIDE.md`) make the smallest possible targeted
  edit and re-read the file immediately before editing. Never revert or reformat changes you did not make
  (uncommitted task 07a changes are in the tree: XRProjectSetup, BuildQuest, QuestSetupTests - leave them alone).
- DO NOT launch Unity or the `unity` CLI. The user has the Editor open. The conductor runs Unity, tests and snapshots.
  Blender 5.2 headless is allowed: "C:/Program Files/Blender Foundation/Blender 5.2/blender.exe" -b.
- Scenes and prefabs are EDITOR-OWNED: never regenerate them through SceneBuilder and do not hand-edit `.unity`/`.prefab`
  YAML. If a scene or prefab must change, write an idempotent batch migration
  `Assets/_Project/Editor/Migration08<a|b|c>.cs` with `public static void Run()`: opens the saved scene/prefab, changes only
  the named fields/objects, saves, logs `MIGRATION_08x_COMPLETE`. It must throw on anything missing and keep all hand edits.
  Plain `.asset` files in `Generated/Stages` may be edited as text or by the migration.
- Do not touch `Assets/Idyllic Fantasy Nature/`, `Packages/`, `Art/Terrain`, or S0/S3 look.
- Check every API against `Library/PackageCache` sources. Keep and update tests so they describe the new behaviour; do not
  weaken a test just to pass. New behaviour gets EditMode tests. Player-facing text is Korean and English via Localization.
- Third-party code only with a licence that allows it (MIT/CC0/Unlicense), licence file kept. Do NOT copy from Shadertoy
  or the "Heartfelt" rain shader (non-commercial licence) or from repositories without a licence.
- Do not commit. Final message: files changed, the migration to run, numbers chosen, anything you are unsure about.
