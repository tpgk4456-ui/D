# Task 02 — Fix round 1

Context: read `.orchestra/task-02-idyllic-s0-s1.md` (original task) first. Your implementation compiled after the orchestrator added `Assets/_Project/Scripts/Scenery/EyesOnTheLight.Scenery.asmref` (reference `EyesOnTheLight.Runtime`) — keep it; any new runtime folder needs the same.

## Failure from the orchestrator's Unity run
`BuildAll.Run` threw:
```
InvalidOperationException: Unsafe or unsupported Idyllic trunk anchor: S0_Trunk_01
```
(from `CreateShoreTrunks(IdyllicLayout, GameObject)` in `SceneBuilder.Idyllic.cs`). Because the build aborted, 93 EditMode tests failed downstream. Full log: `.orchestra/unity-build2.log`, test results: `.orchestra/TestResults-EditMode2.xml`.
Diagnose it from the code (likely: the short raycast `ceiling: floor + 0.12f` misses the sand, and/or `IdyllicShoreClear` with 1.5 m + footprint*scale rejects an anchor that the ORIGINAL game only kept 1.25 m clear). Fix it robustly:
- Trunk anchors are authored gameplay positions: place the tree exactly at the anchor's XZ, snap to the sand/shore surface with a normal-height raycast, and apply the ORIGINAL clearance rule for trunks (≥ 1.25 m from every quest approach, as the original `ExportedTrunksHaveMatchingCollidersAndClearEveryQuestApproach` test did). Keep 1.5 m for all other scatter.

## Requested changes
1. **Restore trunk colliders (gameplay).** The original game blocked walking through the 8 shore trees with a `CapsuleCollider` on each `S0_Trunk_*` anchor. Restore that: each anchor gets a CapsuleCollider sized to the new Idyllic tree's trunk base (measure from the instance's mesh near the ground; radius roughly the trunk radius, height ≥ 1 m). The "no collider under `Idyllic Background`" rule still holds — the colliders live on the Lakeshore anchors, not on the Idyllic instances. Update `ShorePlaytestFixTests.IdyllicTrunksRetainAnchorsAndClearEveryQuestApproach` so it again asserts 8 trunk CapsuleColliders that clear every quest approach by ≥ 1.25 m and that the 1.5 m lanes stay tree-free (lane check against those colliders, as originally).
2. **Remove the old low-poly baked trees.** `Lakeshore.fbx` is one joined mesh that still contains the 8 old low-poly trees (trunk + green canopy) at the `S0_Trunk_*` anchors, so they now overlap the Idyllic trees. In the generator, build a derived mesh asset (save under `Assets/_Project/Generated/Idyllic/`, deterministic, overwritten on rebuild) from the Lakeshore mesh that drops the triangles belonging to those trees (e.g. triangles whose vertices are all within ~1.6 m XZ of an anchor AND above the local sand height + 0.05 m; verify visually-safe by checking you do not remove sand triangles). Assign it to the Lakeshore MeshFilter; keep exactly one MeshRenderer on Lakeshore. Add an EditMode test that no Lakeshore vertex remains more than 0.3 m above the sand within 1.2 m of each trunk anchor.
3. **Idyllic ground look for S0.** The sand, mainland and hills still render with the flat low-poly vertex-colour look, which clashes with the Idyllic assets. Create a URP-compatible lit shader `EyesOnTheLight/IdyllicGroundTriplanar` (HLSL, `Assets/_Project/Art/Shaders/`), using world-space triplanar mapping (meshes may lack UVs) with Idyllic ground textures from `Assets/Idyllic Fantasy Nature/Textures/Ground/` (Sand, Grass, Forest, Dirt, Rock; albedo + normal where available). Blend: vertex colour decides sand vs. grass/forest (sandy/beige vertex colours → Sand; green → Grass/Forest), steep slopes (normal.y < ~0.6) → Rock; keep vertex colour as a gentle tint. Support main light + shadows + fog + ambient (follow the project's existing `EyesOnTheLight/VertexColorLowPoly` shader for URP include/pass structure, including ShadowCaster and DepthOnly/DepthNormals passes). Make sure `XRProjectSetup.EnsureRuntimeShaders` (or whatever keeps shaders in builds) includes it. Apply it to Lakeshore (S0), `S0 Mainland Land`, the mainland dressing mesh, and Hills in S0. Texture tiling ~ 4–6 m per repeat for grass/sand.
   - If existing tests assert the vertex-colour shader name on these meshes, update only that assertion to the new shader, keep every geometry/vertex-colour/budget assertion, and list the change.
4. Keep everything else from the original task. Do not touch S2/S3 output.

## Done criteria
- Code compiles for Unity 6000.6.2f1 (check against the installed Unity assemblies as you did before).
- Do NOT launch Unity; the orchestrator will run BuildAll, EditMode tests and snapshots.
- Final message: root cause of the S0_Trunk_01 failure, what you changed for each item, tests changed and why.
