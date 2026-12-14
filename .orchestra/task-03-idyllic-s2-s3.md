# Task 03 — Restyle S2 (WalkOnWater) and S3 (ReachJesus) backgrounds with "Idyllic Fantasy Nature"

## Context
Read first: `.orchestra/task-02-idyllic-s0-s1.md`, `.orchestra/task-02-fix1.md`, `.orchestra/task-02-fix2.md`. Task 02 is DONE and verified (BuildAll OK, EditMode 385 passed / 0 failed / 10 expected skips). S0/S1 now use `Assets/_Project/Editor/SceneBuilder.Idyllic.cs` (IdyllicLayout, PlaceIdyllic, ScatterIdyllic, IdyllicRevealClear, CreateIdyllicShore, CreateIdyllicLake, S1 generated storm skybox `Generated/Idyllic/S1 Idyllic Storm Skybox.mat`), runtime `Scripts/Scenery/IdyllicVegetation.cs`, tests `Tests/EditMode/IdyllicBackgroundTests.cs`. Reuse those helpers — do not duplicate them. S0/S1 output must stay exactly as it is now (same counts: S0 251, S1 180, same placements; deterministic seeds unchanged).

Snapshots of the current state: `.orchestra/snapshots/` (`S2_WalkOnWater.png`, `S2_closeup.png`, `S2_obstacles.png`, `S2_hint.png`, `S3_ReachJesus.png`, plus S0/S1 for the target look).

## S2 — WalkOnWater (index 2, storm)
Scene facts (`SceneBuilder.cs` `CreateWalking` / `CreateWalkingDecoration`): player starts near origin and walks +Z toward Jesus at `WalkOnWaterDirector.DefaultLightDistance` = 110 m. Witness boat at (0, -0.035, -9). Obstacles (debris, side waves, lightning circles, wave wall) spawn along the walking route with lateral dodging. Existing decoration (WaveWall, Barrel, Plank under `Walking Scene Decoration`) must remain and keep its test (`WalkingDecorationStaysOutsideLaneWithoutCollidersOrObstacles`: |x| ≥ 2.5 m, no colliders).
Implement `CreateIdyllicWalking(Rig rig, Transform target)` and call it from the builder for index 2:
- Skybox: reuse the same generated storm skybox material as S1 (same asset, do not create a second copy). Keep S2 storm fog/lighting/lightning/sinking volume unchanged.
- Distant shoreline ring like S1 (cliffs + fir/broadleaf belts on cliff tops, 160–400 m from origin), with a gap so nothing sits in the sight corridor toward Jesus: reject any instance whose bounds intersect the box x ∈ [-60, 60], z ∈ [-20, 260] (the walk route, the light beacon and its glow column must stay unobstructed from every point along the route).
- A few water-plant patches (LilyPads, Waterlily, Reeds, Cattail — no FloatingLeafs) only at |x| ≥ 14 m, z ∈ [-15, 120], so they give a sense of progress while walking but never enter the obstacle/dodge area.
- No colliders, static batching, distant-shadow rule, ≤ 350 instances, deterministic seed (new seed for S2).

## S3 — ReachJesus (index 3, calm dawn ending)
Scene facts (`CreateEnding`): Jesus at 3 m in front of the head (`FrameReachingJesus`), witness boat `Boat_Calm` at (8.36, -0.035, 23.6), result panel and ending sequence in front of the player. Sun is warm dawn (index 3: colour (1, 0.7, 0.42), elevation 10°), fog on.
Implement `CreateIdyllicEnding(Rig rig, Transform jesus)` for index 3:
- Skybox: generate a dawn copy of the Idyllic skybox (`Generated/Idyllic/S3 Idyllic Dawn Skybox.mat`, same shader/cloud texture as the package skybox, warm golden-pink tint, exposure tuned so it reads as calm sunrise). Adjust S3 ambient/fog colour to match it (warm, light). Keep the sun as is unless needed for harmony.
- Calm, beautiful shoreline: a ring of cliffs with blossom trees (BlossomTree_*), willows and broadleaf trees at 120–350 m, flower meadows on cliff tops where they sit on ground, plus GodRays if cheap. Keep the area in front of the player clear: no instance whose bounds intersect the region within 40 m of the player in the forward half-space (z > head.z - 5), and nothing that occludes Jesus, the witness boat, or the result panel/subtitles from the head position.
- Water plants (lily pads, waterlilies) scattered calmly at 10–60 m, not within 6 m of the witness boat and not in front of the player within the 40 m clear region.
- Same rules: no colliders, static, shadows off beyond 40 m, ≤ 350 instances, deterministic new seed.

## Tests (EditMode)
- Extend `IdyllicBackgroundTests` for indices 2 and 3: `Idyllic Background` root exists with > 40 instances, all from the package, no colliders, ≤ 350, static flags, distant shadows off, skybox expectations (S2 = the S1 storm asset, S3 = the generated dawn copy using the package skybox shader and cloud texture).
- S2: no instance bounds intersect x ∈ [-60, 60], z ∈ [-20, 260]; water plants all have |x| ≥ 14.
- S3: no instance in the 40 m forward clear region; none within 6 m of the witness boat; a raycast/segment from the head to Jesus, to the boat, and to the result panel hits no Idyllic renderer bounds.
- Update `SceneBuilderTests.SavedScenesHaveNoMissingScriptsAndKeepPersistentEnvironmentAssets` skybox expectations for 2 and 3 (they currently expect the panoramic `Sky_Storm`/`Sky_Dawn` or fallback). List every test you change and why. Do not weaken gameplay tests (walking, obstacles, rescue, ending, result panel, beacon/halo/reflection visibility).
- Note: `Material.FindPass` is unreliable under `-nographics`; use `ShaderUtil.GetShaderData(...).GetSerializedSubshader(0)` pass names if you need to check passes. Compare serialized colours with a tolerance (e.g. `Vector4.Distance < 0.002`).

## Constraints
- Never edit anything under `Assets/Idyllic Fantasy Nature/`.
- S0/S1 generated output unchanged.
- Gameplay of S2/S3 unchanged (walking, wind-up gauge, obstacles, rescue, ending, results).
- Do not launch Unity; the orchestrator runs BuildAll, EditMode tests and snapshots. Code must compile for Unity 6000.6.2f1 / URP 17.7 (check against installed assemblies as before). Any new runtime folder needs an `.asmref` to `EyesOnTheLight.Runtime`.

## Final message
Files changed, S2/S3 counts by group, how each clearance rule is enforced, every test changed and why.
