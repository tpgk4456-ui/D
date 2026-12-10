Updated only [SceneBuilder.cs](/C:/Users/USER/orchestra-test/vr_project/EyesOnTheLight/Assets/_Project/Editor/SceneBuilder.cs:517): widened the player-facing end by reversing the taper, extended it 3.7 m toward the player, and reverted intensity to **1.2**.

At 110 m, 1280×720:

- Width at sample: **26.9 → 33.0 px**; total height: **13.9 → 16.1 px**, versus the **5×5 patch**.
- Water-mesh depth estimate: **7 → 17 visible patch pixels**. Wave occlusion was the main coverage problem.
- `TransformPoint(0,0.1,0)` remains inside the streak at UV **(0.5, 0.6)**.

Sampling, thresholds, halo/column code, and S1’s BoatMaskedWater test remain unchanged. **Roslyn: 0 errors / 0 warnings** across seven configurations. Actual brightness gains await the orchestrator’s Unity rebuild/snapshot rerun.