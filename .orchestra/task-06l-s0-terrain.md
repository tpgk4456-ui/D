# Task 06l — S0 lakeshore rebuilt on a hand-sculptable Unity Terrain (Idyllic demo look)

## User request (Korean, paraphrased)
The user likes the Idyllic Fantasy Nature demo look (reference: dense tall stylized grass carpeting
everything, big moss-covered rock mounds (Rock_Big / Stone_Big), weeping willows, slim firs/cypress,
red/pink flower bushes, a brown dirt path, sea + sand beach behind, warm saturated grading with bloom).
They want S0 to look like that AND to be able to edit the background by hand in the Unity editor
(sculpt hills, paint grass/dirt, place trees/rocks) without Build All Scenes wiping their edits.
Only S0. S1/S2/S3 unchanged.

## Current S0 (read before changing)
- `Editor/SceneBuilder.Shore.cs` `CreateShore`: `Model("Lakeshore")` (beach FBX, sand walk area is cut
  from it by `CreateSandArea`), `Model("Hills")` (back hills FBX), `CreateShoreMainland`
  (`Editor/SceneBuilder.Mainland.cs`, procedural mesh grid under/around the hills, seed 200120),
  crowd/Jesus hill paths via `ShoreHeight(hills, …)`/`HillPath`/`GroundModel` (`SceneBuilder.cs:369`,
  `SceneBuilder.Shore.cs:375-415`), then `CreateIdyllicShore` (`Editor/SceneBuilder.Idyllic.cs:592`)
  scatters Idyllic prefabs and creates `Idyllic Vegetation Globals` with S0 material copies.
- Ground materials: `CreateIdyllicGroundMaterial` (custom `IdyllicGroundTriplanar` shader with Idyllic
  ground textures). Post-processing: `palette.environment` VolumeProfile (`SceneBuilder.cs:~801`).
- Idyllic package (read-only, gitignored, license forbids redistribution):
  `Assets/Idyllic Fantasy Nature/` — `Terrain Layer/*.terrainlayer` (Grass, Forest, Dirt, Dirt_Stone,
  Sand, Rock, Cobblestone), `Prefabs/` (Grass_01-03, Plant_*, Flower_*, FlowerMeadow_*, Bush_*,
  Rock_Big/Medium/Small_*, Stone_Big/Medium_*, WillowTree_*, Fir_*, BroadleafTree_*, BlossomTree_*,
  GodRays, Particles, ButterflySpawnArea), `Demo/Demo.unity` + `Demo/Settings/Land_Terrain.asset`
  (study how the demo sets up its terrain, detail grass and post-processing — read the Documentation.pdf
  if useful — but do NOT copy the demo TerrainData/scene into `_Project`; build our own).
- Tests touching S0: `Tests/EditMode/IdyllicBackgroundTests.cs`, `ShorePlaytestFixTests.cs`,
  `SceneBuilderTests.cs`, S0 PlayMode tests (quests, teleport, crowd/Jesus paths). Read them.

## Architecture (required)
1. Hand-owned assets, created ONCE by the builder, then never overwritten by Build All Scenes:
   - `Assets/_Project/Art/Terrain/S0_TerrainData.asset` (TerrainData)
   - `Assets/_Project/Art/Backgrounds/S0_Background.prefab` (root "S0 Background": Terrain GameObject
     referencing the TerrainData + all hand-placeable props: rocks, trees, bushes, flowers, GodRays…)
   Builder: if the prefab does NOT exist → generate it (step 2), save prefab + TerrainData.
   If it exists → only `PrefabUtility.InstantiatePrefab` it. Never write those assets in that path.
   Two menu items: "Eyes on the Light/S0 배경 편집 (프리팹 열기)" (open in Prefab Mode; if missing, say
   run Build All Scenes first) and "Eyes on the Light/S0 배경 코드로 다시 생성" (confirm dialog
   "직접 편집한 배경이 모두 사라집니다", then delete both assets and rebuild).
2. First-time generation (must keep gameplay working):
   - Terrain replaces `Hills` + `S0 Mainland Terrain` visually. Heightmap: sample the current Hills +
     Mainland surfaces (reuse the existing sampling helpers / temporary colliders) so that the crowd path
     (-13,56.5)->(-5,57.5) and Jesus path (18,90)->(21,95) heights are within 0.15 m of today, and the
     terrain stays BELOW the Lakeshore sand walk surface over the whole sand area (no terrain poking
     through the beach). Terrain size large enough to reach the horizon cliffs region; resolution ≥ 513.
     Then add gentle mounds/undulation away from gameplay areas for the demo look.
   - Hills/Mainland meshes are no longer rendered (remove or disable), but gameplay that sampled them
     must now sample the Terrain (`Terrain.SampleHeight`): `ShoreHeight` callers, `HillPath`,
     `GroundModel`, `CreateShoreLookPoints`, Idyllic ground sampling, any collider used by gameplay.
     Add a TerrainCollider. At runtime (and in the prefab path) crowd/Jesus paths must still sit on the
     ground: re-sample their path heights from the instantiated terrain at build time.
   - Terrain layers: reference the Idyllic `.terrainlayer` assets (Grass main, Forest variation, Dirt path,
     Sand near the beach edge, Rock on steep slopes). Paint a dirt path from the beach/quest area toward
     the hills (avoid quest items).
   - Detail grass: Idyllic grass/flower prefabs or textures as terrain detail layers, DENSE near the
     playable shore (demo-like carpet) and fading out with distance. Set `detailObjectDistance`,
     `detailObjectDensity` and per-layer density so the S0 snapshot camera view reads as a full carpet but
     total detail instances stay VR-reasonable (document the numbers). Grass must not cover the sand walk
     area or the water.
   - Props: big moss rocks (Rock_Big_*, Stone_Big_*) clustered as mounds, willows (WillowTree_*_Green),
     slim firs (Fir_*), broadleaf/blossom trees, flower bushes (Bush_*, FlowerMeadow_*), all as children of
     "S0 Background" (terrain trees are NOT required; prefab children are easier to hand-edit).
     Keep every existing S0 clearance rule (quest items, sockets, stake/knot, disciples, start, paths,
     boat reveal, `IdyllicShoreClear`, trunk clearance). Foreground framing like the reference: something
     tall at the left/right edges of the default title/start view, but never blocking quests or the boat.
   - Materials: Idyllic `IdyllicVegetation` globals must never write into package materials. Keep using
     S0 material copies; on the scene instance remap package materials to copies as scene overrides
     (do not modify the prefab), then build "Idyllic Vegetation Globals" from them.
3. Look: tune `palette.environment` for S0 only (or an S0-specific profile) toward the reference — warm,
   saturated, soft bloom, slightly bright sky. Do not change S1/S2/S3 profiles.
4. Unchanged: Lakeshore beach mesh, sand walk area, water, boat, quest objects, disciples, title UI.

## Tests
- Update S0 tests that referenced Hills/Mainland/scatter counts to the new structure; keep all gameplay
  clearance/reachability tests (failure messages must say which object blocks what, in plain words).
- New: S0 has a Terrain whose terrainData is `Art/Terrain/S0_TerrainData.asset`; "S0 Background" is a
  prefab instance of `Art/Backgrounds/S0_Background.prefab`.
- New: terrain height < sand walk surface height at sampled sand points; crowd/Jesus path heights within
  0.15 m of terrain.
- New: second BuildAll leaves both asset files byte-identical (hash before/after).
- New: no S0 renderer uses a package material that `IdyllicVegetation` writes to.

## Constraints
- Never hand-edit `.unity`. Never edit/copy assets of `Assets/Idyllic Fantasy Nature/` (reference only).
- You cannot launch Unity in the sandbox; the conductor runs build/tests/snapshots. Make it compile by
  inspection; grep for every removed symbol.

## Done when
- `.orchestra/task-06l-summary.log`: files changed, terrain/detail numbers, how the hand-edit flow works,
  anything left out.
- Conductor verifies: BuildAll twice (second leaves assets unchanged), EditMode, PlayMode, S0 snapshots
  (`S0_overview`, `S0_inland`, `S0_quest`, `Title`) look like the reference style with a dense grass carpet.
