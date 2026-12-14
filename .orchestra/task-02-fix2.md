# Task 02 — Fix round 2 (final)

Read `.orchestra/task-02-idyllic-s0-s1.md` and `.orchestra/task-02-fix1.md` first. Fix round 1 built successfully:
`IDYLLIC_BACKGROUND S0 instances=251`, `S1 instances=180`. EditMode: 394 total, 382 passed, **2 failed**, 10 skipped (skips are expected: missing external dialogue script / graphics-only pixel tests).
Snapshots are in `.orchestra/snapshots/` (look at `S0_overview.png`, `S0_inland.png`, `S0_bay.png`, `S1_Boat.png`, `S1_light_dialogue.png`, `Title.png`).

## 1. Failing tests (results: `.orchestra/TestResults-EditMode3.xml`)
- `IdyllicBackgroundTests.LakeShorelineAndSidePatchesLeaveTheWholeForwardRevealAreaOpen` — "FloatingLeafs_Green enters the reveal corridor" (line ~291). The `FloatingLeafs_*` prefab's renderer/particle bounds extend far beyond its pivot (probably a particle system or large plane). Either drop `FloatingLeafs_*` from S1 side patches, or compute bounds including ParticleSystem/all renderers and reject correctly. Prefer dropping it from S1.
- `IdyllicBackgroundTests.ShoreGroundUsesIdyllicTriplanarTexturesAndBuildIncludesItsShader` — `Expected: False But was: True` at line ~259. Read the test, find which condition is wrong (test or implementation) and fix the real cause; do not delete the assertion.

## 2. Ground still looks like faceted low-poly patchwork (S0)
In `S0_overview.png` / `S0_bay.png` the mainland and hills show hard per-triangle orange/olive/grey patches. Rework `EyesOnTheLight/IdyllicGroundTriplanar` blending:
- Mainland & Hills: blend Grass ↔ Forest ↔ Dirt with a smooth world-space noise (e.g. value noise on world XZ at ~20–40 m scale) and slope (Rock only on steep slopes, normal.y < ~0.55, with a soft transition); vertex colour must NOT drive the material choice there — at most a very subtle (≤15%) brightness tint.
- Lakeshore (sand beach): Sand dominant; blend to Grass only at the inland edge (use vertex colour or height there, softly).
- Use smooth interpolated normals for lighting if the mesh has split flat normals: compute lighting normal from the triplanar normal maps blended with the geometric normal, and consider a material option `_FlatShadingStrength` (default 0.25) to reduce faceting.
- Overall look should read as continuous grassy hills with a sandy beach, like the Idyllic demo, not a patchwork.

## 3. Remove the old low-poly mainland trees
The mainland dressing mesh (`S0 Mainland Dressing`, built with `MainlandMesh.Box` + `MainlandMesh.Crown`) still renders olive mushroom-shaped low-poly trees across the hills (visible in `S0_inland.png` and `S0_bay.png`). Stop emitting the Crown/Box tree dressing in the generator (keep boundary stones / field stones logic if tests depend on it, but render them with an Idyllic rock look if cheap — e.g. replace their material with a copy of `Materials/Rocks/Rock_Medium_01.mat` shader settings, or the triplanar Rock layer). Idyllic trees already cover the hills. Update only the tests that asserted counts/presence of the removed tree dressing; keep budget, determinism and boundary-stone gameplay assertions. List every test change.

## 4. S1 storm sky
`S1_Boat.png` shows a bright sunny Idyllic sky over dark storm water. For S1 create a generated storm copy of the Idyllic skybox material (under `Assets/_Project/Generated/Idyllic/`) with darker, desaturated, bluish-grey tint/exposure using the properties the Idyllic skybox shader exposes (inspect `Materials/Skybox/Skybox.mat` and its shader). Target: overcast dark storm look matching the existing storm fog colour (0.10, 0.15, 0.24) while keeping cloud shapes. Update the S0/S1 skybox assertion in `SceneBuilderTests` and `IdyllicBackgroundTests` accordingly (S0 = package skybox, S1 = generated storm copy whose shader is the package skybox shader).

## Constraints
Same as before: no edits under `Assets/Idyllic Fantasy Nature/`, no S2/S3 visual change, deterministic output, gameplay geometry/colliders unchanged, do not launch Unity, code must compile for Unity 6000.6.2f1 / URP 17.7.

## Final message
What you changed for each numbered item, tests changed and why.
