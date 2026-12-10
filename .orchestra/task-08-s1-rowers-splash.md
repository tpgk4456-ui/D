# Task 08 — S1: rowers seen from behind + believable bow spray

Context: `vr_project/scene_preview/compare_v3.png` (row "S1", right = Unity snapshot). Concept still: `vr_project/EyesOnTheLight/.orchestra/art_v2/concepts/scene1.png`.
Pipeline: Blender builders `lowpoly_reels/characters.py`, `scene_concepts.py` (`rower`, `wooden_boat`), exporter `lowpoly_reels/export_unity_assets.py` (`boat_storm`, `bow_splash`); Unity scene code `vr_project/EyesOnTheLight/Assets/_Project/Editor/SceneBuilder.cs` (`CreateStormDecoration`, rower placement), `Scripts/Boat/DiscipleRower.cs`, `Scripts/Flow/DecorativeMotion.cs`, tests in `Assets/_Project/Tests/EditMode/SceneBuilderTests.cs`.

## 1. Rowers: show their backs to the player (like the concept)
Now, in the Unity S1 start view, the left rower (navy, variant C) faces the camera and his face fills the lower-left of the frame. The user wants both rowers seen **from behind**, as in the concept still (backs/hair toward the player, faces toward the bow).
- First work out why concept and Unity differ (camera position/direction relative to the seats, character facing in Blender vs. Unity axis mapping). Then fix it properly: rowers face the bow; the player sees backs of heads, shoulders and the oars working on both sides.
- Keep: seats on the thwarts, hands on the oar grips, oars through the gunwale into the water, `Disciple_L/R.fbx` hierarchy `Body` + `Arms` with `Arms` pivoted at the shoulder, `DiscipleRower` cycle still reading as rowing from behind (fix phase/sign if turning them inverts the stroke).
- Neither rower's head may sit closer than ~1.3 m to the player camera or cover more than ~15% of the frame; keep both clearly visible left and right of the mast as in the concept.
- Update the concept still too (scene_concepts uses the same rower), so concept and game agree.

## 2. BowSplash: replace the "iceberg" look
The current BowSplash reads as an opaque white faceted ice shard. Rebuild it as spray:
- Blender (`bow_splash` job): a fan of 3–5 thin curved spray sheets bursting up and outward over the bow gunwale, thinning/tapering to ragged tips, + 25–40 small faceted droplets of varied size scattered above/outward, + a low foam skirt on the water against the hull. Colours white → pale cyan `DFF4FA` → sea-tinted `9CC9D8` at the base. ≤ 1,200 tris. Pivot at the water contact point, same orientation convention as now (report it).
- Unity: give BowSplash its own **semi-transparent** material (e.g. URP Unlit/Particles transparent with vertex colour, alpha ≈ 0.75, no shadows), not the opaque low-poly material. Animate as a repeating burst instead of a constant pulse: every 2.5–4 s grow quickly from ~0.4 to 1.0 scale and rise, then fade out and drop (alpha + scale), short pause, repeat (small runtime component; reuse/extend `DecorativeMotion` or add `SplashBurst`). Keep it at the right side of the bow in the forward view, not covering a rower's head. Optional: a small URP particle burst of droplets synced with the sheet.

## Tests
Add/adjust EditMode tests: rowers' facing — each rower's head forward vector points away from the player camera (dot(headForward, camToHead) > 0.5) and head distance from camera ≥ 1.3 m; BowSplash uses a transparent material and has the burst component. Existing tests must keep passing (no SendMessage in EditMode tests).

## Run / done when
- Blender: `& "C:/Program Files/Blender Foundation/Blender 5.2/blender.exe" -b --factory-startup -P lowpoly_reels/export_unity_assets.py -- --out vr_project/EyesOnTheLight/.orchestra/art_v2 --skip-sky --only boat_storm,bow_splash --review vr_project/EyesOnTheLight/.orchestra/art_v2/review` → QA pass for all exported assets; inspect the review PNGs for `Disciple_L`, `Disciple_R`, `BowSplash`.
- Concept: `... -P lowpoly_reels/scene_concepts.py -- --scene 1 --preview --out-dir vr_project/EyesOnTheLight/.orchestra/art_v2/concepts` and look at it.
- C# compiles with the Roslyn source-check approach from Tasks 04/06/07 (0 errors, 0 warnings). Unity can't run in your sandbox; the orchestrator builds, tests and snapshots.
- Edit the main project `vr_project/EyesOnTheLight`, never `_preview_copy`. Summarize changed files, the cause you found for the facing difference, and chosen values.
