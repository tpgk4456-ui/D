# Task 23 — Visual fixes: S1 black boom bar, S0 concrete-looking boundary stones

Unity project `vr_project/EyesOnTheLight` (Unity 6000.6.2f1, URP, low-poly vertex-colour art, Quest budget). Orchestrator snapshots (`vr_project/_preview_copy/.orchestra/snapshots/S1_Boat.png`, `S0_inland.png`) show two problems. Another agent is working in parallel on character expression FBX files (task 24: `lowpoly_reels/*`, `Assets/_Project/Art/**/Disciple*`, `Jesus*`, `Peter*` FBX, expression tests) — do NOT touch those.

## 1. S1: the swinging boom reads as a flat black bar across the horizon
`SceneBuilder.cs` (~line 393–415) builds "SwingingBoom Pivot" at (0, 1.72, 1.77) scaled z×1.5 with a bare `PrimitiveType.Cube` 0.16×0.16×4.2 m ("Bare Swinging Boom"), resting at -swingAngle (-65°). From the stern camera it sits at eye height and is seen edge-on as a long, uniformly dark, perfectly straight bar that runs off the right side of the screen right on the horizon line (S1_Boat.png, S1_dialogue.png).
Fix so it reads as a wooden spar of the boat:
- Replace the cube with a faceted, slightly tapered round spar (6–8 sides, vertex-coloured wood with lighter top / darker underside facets and a couple of lashing bands), using the same lit low-poly vertex-colour material as the boat, so it is not near-black under the storm lighting.
- At rest it must not lie on/along the horizon line in the player's default view: e.g. rest it angled so that the visible part is clearly above or clearly below the horizon and it doesn't span the whole screen width; shorten the VISUAL length if needed (the end may be partly off-screen but should not look like a UI bar). Keep the hazard gameplay intact: pivot, swing timing, trigger collider (centre/size), head-height crossing during swings, creak, ducking penalty, and task 21 sail/yard sightline tests.
- Check the snapshot reads well both in S1_Boat and S1_dialogue framing.

## 2. S0: boundary stones look like a continuous grey concrete curb
`SceneBuilder.Mainland.cs` `InlandBoundaryStones` places identical 0.55 m grey boxes every 0.7 m along the inland sand edges (x=-13.5, z=-5.8, z=10), producing a continuous grey wall/step between sand and grass (S0_inland.png).
Fix so it reads as a natural, low, irregular dry-stone border / scattered field stones in the same low-poly style:
- Irregular faceted rocks (reuse/derive the existing low-poly rock/Crown-style faceting), varied size (≈0.3–0.7 m), varied yaw/tilt, small gaps, a few clustered pairs, slight colour variation (warm grey/tan/mossy greens matching the mainland palette, not flat concrete grey), partially sunk into the ground. Blend the sand→grass seam so there is no visible vertical step/cliff face (if the step is from the terrain/sand mesh rather than the stones, smooth it).
- It must still clearly signal "edge of walkable area" and the existing invisible bank boundary colliders, teleport/desktop bounds, path, and tests (MainlandSceneTests, ShoreTeleportAndDesktopBoundsUseOnlyDrySand, etc.) must keep passing. Stay within the Quest triangle budget asserted by tests (update the budget only with justification).

## Tests / verification
- Add/adjust EditMode tests: boom visual is not a Cube primitive, uses the lit vertex-colour material, and its rest pose does not lie within ±2° of the camera's horizon pitch over the visible screen span (or equivalent geometric check); boundary stones vary in size/rotation and there is no continuous gap-free run longer than ~2 m.
- Roslyn 0 errors / 0 warnings; standalone model tests pass. Unity cannot run in your sandbox — the orchestrator will rebuild scenes, run Unity tests and snapshots. Do not edit `_preview_copy`.
- Read and apply `unity-lighting-vfx`, `unity-performance` and `hz-immersive-designer` (comfort) skills where relevant. Finish with a short summary of root cause, changes, changed files.
