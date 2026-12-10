# Task 20 — S0: the shore must be part of the mainland, not an island

Unity project: `vr_project/EyesOnTheLight`; Blender pipeline in `lowpoly_reels/` (Blender 5.2, see `export_unity_assets.py`, `island_gen.py`, `scene_concepts.py` if present). Another Codex agent works **in parallel** on the title UI / DesktopMode / `Editor/SceneBuilder.cs` title code (task 19) — do not edit those. Your files: `Editor/SceneBuilder.Shore.cs` (+ new partial file if needed), shore art under `Assets/_Project/Art`, Blender scripts in `lowpoly_reels/`, tests.

User feedback: "In S0 I don't understand why we set off from a deserted island. Make the shore connect to the mountains over there."
Look at `vr_project/_preview_copy/.orchestra/snapshots/S0_overview.png` (top-down: a flat sand peninsula floating in open water, trees only at the tip) and `S0_Lakeshore.png` (player view: beach in front, lake, hills across the water in the distance).

## Do
- Make S0 read as the north-west shore of the Sea of Galilee on the **mainland**: behind and beside the beach (away from the lake/boat side) the land continues as grassy low-poly terrain that rises into rolling hills which join the existing distant mountain range, so from the beach and from above there is no open water behind or around the land except the lake in front. Add a sweeping coastline that curves around to meet the far hills on at least one side so the lake is clearly enclosed by land (bay feel).
- Art direction: same flat-shaded low-poly, vertex-colour style and palette as the existing sand/hills (`character_design/character_spec.md` palette, sand `#D9B98A`-ish, olive/grass greens, rocky grey-browns); scatter a few olive/terebinth trees, rocks, a dirt path leading inland, maybe 2–3 small stone houses/walls of a fishing village (Capernaum/Bethsaida feel) on the slope — modest polycount (Quest budget: keep the added geometry < ~25k tris, combine static meshes, mark static, one material/vertex colours).
- Either generate the mainland procedurally in the builder (simple noise heightfield with flat-shaded triangles and vertex colours by height/slope) or build it in Blender and export through the existing pipeline — your choice; keep the build deterministic.
- Gameplay must not change: the walk area stays the existing dry-sand `ShoreWalkArea` (invisible boundaries already exist — make sure the player still can't walk up into the hills, and that boundaries match the new terrain edge visually, e.g. rocks/bushes/low wall along the inland edge). Items, quests, boat, disciples, title composition (opening view) keep working. The far hills must not be clipped by the camera far plane; fog/haze keeps depth.
- Check S0 lighting at sunset (the departure sequence) still looks right on the new terrain.
- SceneSnapshot: keep `S0_overview.png` (it must now show the beach attached to land) and add `S0_inland.png` looking from the beach back toward the hills.

## Tests
- Keep all existing tests passing (ShoreWalkArea, smoke tests). Add a test that the S0 scene contains the mainland terrain and that a downward ray from points just inland of the sand boundary hits land, not water.
- Roslyn source-check 0 errors / 0 warnings; run Blender scripts yourself if you use them. Unity can't run in your sandbox — the orchestrator builds, tests, snapshots. Do not edit `_preview_copy`. Summarize changed files and the triangle count you added.
