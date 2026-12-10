Implemented Task 07 in the main project.

- **S0:** Removed the shore tint (`1,1,1`), preserving green foliage. Expected sunlit sand: approximately RGB **203,175,133** (`#CBAF85`), before post-processing.
- **S1:** Fixed lightning backface culling with a two-sided, unfogged additive shader. Bolt centre: **(43,32,100)**; expected viewport **(0.705,0.756)**. Added the requested snapshot-path regression test.
- **BowSplash:** Boat-local **(2.4,0.65,3.5)**, scale **1.75×**.
- **S2:** Halo **7° / 7.38 m**, opacity **0.8**, HDR multiplier **2.2**; column **2.2×5.2 m**, opacity **0.65**, HDR **1.8**; added a bright core. Snapshot logic now checks rendered halo and column contrast.
- **Peter:** Added rear/side curls, regenerated the sheets and FBX, and visually checked the turnaround. **2,398 triangles; mesh QA passed.**

Changed sources: `SceneBuilder.cs`, `SceneSnapshot.cs`, `Billboard.cs`, `SceneBuilderTests.cs`, new `UnfoggedAdditive.shader` plus `.meta`, and `lowpoly_reels/characters.py`. Regenerated character sheets/metrics, `Peter_Standing.fbx`, and its export-report entry.

All four assemblies pass Roslyn compilation with **0 errors and 0 warnings**. [Validation outputs](C:/Users/USER/orchestra-test/vr_project/EyesOnTheLight/Temp/Task07SourceCheck/results.json) are saved under `Temp/Task07SourceCheck`. Unity tests and fresh scene snapshots remain for the orchestrator, as specified.