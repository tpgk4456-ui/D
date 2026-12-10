# Task 09 — S2: make the light column a real beacon

Current S2 start-view snapshot: `vr_project/_preview_copy/.orchestra/snapshots/S2_WalkOnWater.png` (look at it). Jesus is at 60 m (target `(0,1.7,60)`, gameplay — do NOT move target, colliders, focus/fear logic). The halo disc (7°, 7.38 m) reads well, but the "Cream Light Column" (`SceneBuilder.cs` `CreateJesus`, quad 2.2 × 5.2 m, `palette.column`, `Halo(..., column: true)`) is shorter than the halo, so it is completely hidden behind it. The user asked to strengthen the column.

Code: `Assets/_Project/Editor/SceneBuilder.cs` (`CreateJesus`, `GlowQuad`, `Halo`), `Assets/_Project/Scripts/Flow/Billboard.cs`, shader `Assets/_Project/Art/Shaders/UnfoggedAdditive.shader`, snapshot check `Editor/SceneSnapshot.cs` `VerifyWalkingGlow`, tests `Tests/EditMode/SceneBuilderTests.cs`.

## Goals (concept: a heavenly beam marking where to look, "Eyes on the Light")
1. **Tall beam**: a narrow vertical shaft of cream light (`FFF1D6`) rising from the water at Jesus up into the storm clouds — roughly 35–50 m tall (clearly extending well above the halo, reaching the cloud band in the start view), ~1.6–2.5 m wide at the base, slightly widening and fading toward the top, soft edges, brightest just above the halo. Y-axis billboard, additive, unfogged (or lightly fogged) so it reads through the storm. Optionally 2 layered quads (inner bright core + wider faint outer glow) and a very slow shimmer (alpha ±10%, ≥ 3 s period — no flicker; VR comfort).
2. **Water reflection streak**: a flat additive quad lying just above the water surface from the base of the beam toward the player (≈ 25–40 m long, narrow near the player, widening/brightening toward Jesus, broken/soft edge via gradient), cream/gold, so the sea shows a path of light like the concept. It must not cover the existing gold wake glints badly or z-fight with water (lift a few cm, ZWrite off).
3. **Distance fade**: as the player approaches (< ~15 m from Jesus), fade the beam and streak down to ~30% so the final approach isn't blinding, using a small runtime component (e.g. `BeaconFade`) reading the main camera position. S1 (Jesus far away as the approaching light) may reuse the beam if it fits — optional.
4. Keep the existing halo + bright core. Do not change S3 (reaching Jesus has no column).

## Verification
- Update `VerifyWalkingGlow`: sample the column at a point **above the halo** (e.g. 2× halo radius above Jesus' head in screen space) and require a clear gain (≥ 0.10) over the baseline with the glow hidden; also sample the reflection streak on the water between player and Jesus (gain ≥ 0.06). Log `SNAPSHOT_S2_GLOW` with all gains.
- EditMode tests: beam top ≥ 30 m above the water and beam width ≤ 3 m; streak lies on the water plane, between player and Jesus, no colliders; BeaconFade present and its alpha at 10 m < alpha at 50 m (call public methods, no SendMessage). Existing tests must keep passing.
- C# compiles with the Roslyn source-check approach from Tasks 04/06/07/08 (0 errors, 0 warnings). Unity can't run in your sandbox; the orchestrator builds, tests and snapshots.
- Edit only the main project `vr_project/EyesOnTheLight` (not `_preview_copy`, not `lowpoly_reels`). Summarize changed files and chosen sizes/opacity values.
