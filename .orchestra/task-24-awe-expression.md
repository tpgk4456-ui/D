# Task 24 — Make the "awe" expression clearly readable

Expression variants from task 22 (see `.orchestra/task-22-storm-expressions.md` and `.orchestra/art_v2/expressions_sheet_review.png`). Review result: `afraid` (round "o" mouth) and `worried` read well, but `awe` (used for S3 disciples after the storm) is almost indistinguishable from `smile`/neutral — at 3–5 m in VR it will not read.

Another agent is working in parallel on task 23 (S1 boom visual in `SceneBuilder.cs`, S0 boundary stones in `SceneBuilder.Mainland.cs`) — do NOT touch those areas.

## Do
- In the Blender pipeline (`lowpoly_reels/characters.py` and related, Blender 5.2), redesign `awe` so it is unmistakable at distance while staying reverent, not frightened or grinning: clearly raised and arched brows (higher than worried, no inner-up angle), eyes slightly wider (bigger whites/highlight if the style supports it), and a soft open mouth that is a taller vertical oval/rounded-rectangle than afraid's small "o" but with a gentle (not downturned) shape — optionally faint warm cheek tint. Keep the same art style, palette, proportions, triangle counts per model (tests assert original triangle counts and rigid parts), rigs and import settings.
- Re-export all `*_Awe` FBX variants (same names/paths), regenerate `vr_project/EyesOnTheLight/.orchestra/art_v2/expressions_sheet.png` and `expressions_sheet_review.png`, and add a distance check image `art_v2/expressions_distance.png` rendering smile/worried/afraid/awe of one disciple at a size equivalent to ~4 m in a Quest view (~40–60 px face height) so the orchestrator can verify readability.
- Run `check_character_assets.py`/Blender QA and FBX round-trip checks; keep Unity tests for expression models passing (update only if they need the new geometry, never by weakening them).

## Skills
`blender-facial-shapekeys`, `blender-stylized-npr`, `blender-asset-qa`, `blender-export-pipelines`, `hz-unity-fbx-import`. Roslyn 0/0 if any C# is touched. Unity can't run in your sandbox; don't edit `_preview_copy`. Finish with a short summary (what changed in the face, files, QA results).
