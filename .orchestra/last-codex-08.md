Implemented in the main project and inspected the regenerated [concept render](C:/Users/USER/orchestra-test/vr_project/EyesOnTheLight/.orchestra/art_v2/concepts/scene1.png) and asset review PNGs.

- **Cause:** Characters faced Blender −Y while the bow is +Y. Export preserves that layout; Unity’s camera was also 2.72 m closer than the original concept camera.
- **Rowers:** Now face the bow, with shoulder pivots and hand/oar contact preserved. Camera Z is **−4.15 m**. Heads are **3.19 / 4.66 m** away and occupy **12.6% / 8.3%** of frame height. Stroke amplitude is **14°**, retaining phases 0/π.
- **Spray:** Four curved sheets, 36 droplets, eight foam pieces; **1,152 triangles**. Dedicated transparent vertex-colour shader, opacity **0.75**, no shadows. Placement **(1.9, 0.04, 3.9)**, scale **1.75**, yaw **180°**. Pivot remains at water contact; authored −Y lean becomes Unity −Z before placement rotation.
- **Burst:** Repeats every **3.2 s**, grows over **0.22 s**, fades over **0.9 s**, rises **0.22 m**, then drops and pauses. Snapshots capture its peak.

Changed sources: `characters.py`, `scene_concepts.py`, `export_unity_assets.py`, `check_character_assets.py`; `SceneBuilder.cs`, `SceneSnapshot.cs`, `SceneBuilderTests.cs`; new `SplashBurst.cs`, `SplashBurstTests.cs`, and `VertexColorSpray.shader`, with metadata. Regenerated five FBXs in staging and main Assets, review images, concept, and reports.

All five exports pass QA; all 22 FBXs pass round-trip checks. Accepted warnings cover existing hull seams, assembly heights, submerged blade tips, and intentionally thin spray skins. All four assemblies pass [Roslyn compilation](C:/Users/USER/orchestra-test/vr_project/EyesOnTheLight/Temp/Task08SourceCheck/results.json) with **0 errors and 0 warnings**.

Unity build, test execution, and snapshots remain for the orchestrator, as specified.