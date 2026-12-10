# Task 22 — Character facial expressions: no smiling in the storm

Blender pipeline: `lowpoly_reels/characters.py` (faces are part of the vertex-coloured low-poly heads; see also `character_man.py`, `check_character_assets.py`) and `lowpoly_reels/export_unity_assets.py` → FBX in `vr_project/EyesOnTheLight/Assets/_Project/Art/...`. Character spec: `vr_project/character_design/character_spec.md`. Unity scene code chooses the models in `Editor/SceneBuilder*.cs` (S0 shore disciples in `SceneBuilder.Shore.cs`, S1/S2/S3 boat disciples, Peter, Jesus elsewhere). Another agent may work in parallel on S1 sail/bailing/lightning (task 21: `BailingController/Model`, `SceneBuilder.BoatMissions.cs`, boat sail, lightning) — touch only the lines that pick character models there.

User feedback: "The characters are smiling even though it's an urgent situation — that's weird."

## Do
- Add an `expression` parameter to the character builder with at least: `smile` (current default, keep for S0), `worried` (brows angled up in the middle, eyes slightly wider, small flat/downturned mouth), `afraid` (brows high, wide eyes, small open "o" mouth — for the storm peak / Peter sinking), `awe` (S3 after the storm: soft open mouth, raised brows, no grin), and `calm` for Jesus (gentle closed-mouth half smile, steady brows — Jesus is never afraid). Keep the same art style, palette and face proportions; the faces must read clearly at 3–5 m in VR (use the existing face geometry/vertex-colour approach, just reshape brow/mouth/eye pieces).
- Export variants (e.g. `Disciple_A_Worried.fbx`, `…_Afraid`, `…_Awe`, `Jesus_Calm`, `Peter_Afraid` if Peter's model is visible anywhere — names your choice, consistent with the existing naming) and run the export yourself in Blender 5.2; regenerate any preview/turnaround image the pipeline makes so the orchestrator can check the faces (save a contact sheet PNG of all expressions to `vr_project/EyesOnTheLight/.orchestra/art_v2/expressions_sheet.png`).
- Use them: S0 = smile (unchanged); S1 storm (every disciple whose face can be seen at any time, incl. dialogue reaction shots and any disciple turning toward the player) = worried, switching to afraid during the ghost/light reveal if there is a moment for it (a swap of models/meshes at runtime is fine, or just use afraid for the most frightened speaker per the dialogue script `vr_project/story/dialogue_script_en.md`); S2 disciples in the boat = afraid/worried; S3 = awe; Jesus everywhere = calm.
- Keep rigs/animations (DiscipleRower etc.) and polycounts unchanged.

## Tests
- Update the character asset checks (`check_character_assets.py` and Unity EditMode tests that count/validate character models) so the new variants are covered; add a Unity test that S1/S2 scenes contain no `smile` disciple variants and Jesus uses `calm`.
- Roslyn 0 errors / 0 warnings. Unity can't run in your sandbox — the orchestrator rebuilds scenes, tests, snapshots. Do not edit `_preview_copy`. Summarize changed files and which variant each scene uses.

## Skills to read first (installed in `~/.codex/skills/`, also `C:/Users/USER/orchestra-test/blender-skills/skills`)
- `blender-facial-shapekeys` (expression design / readable faces), `blender-stylized-npr` (keep the flat low-poly look), `blender-export-pipelines` + `blender-asset-qa` (FBX export, naming, validation), `blender-game-optimization` (keep polycount).
- `hz-unity-fbx-import` (Unity import settings for the new FBX variants).
Mention in your summary which skill guidance you applied.
