Implemented after inspecting the referenced snapshot.

- [SceneBuilder.cs](/C:/Users/USER/orchestra-test/vr_project/EyesOnTheLight/Assets/_Project/Editor/SceneBuilder.cs): 42 m cream beam, widening from 1.9–2.8 m; opacity **0.65**, intensity **1.8**. Added a 36 × 3 m reflection, 6 cm above water; opacity **0.30**, intensity **1.2**. S1 reuses the beam.
- [BeaconFade.cs](/C:/Users/USER/orchestra-test/vr_project/EyesOnTheLight/Assets/_Project/Scripts/Flow/BeaconFade.cs): smoothly fades both effects below 15 m to **30%** at 3 m.
- Updated `SceneSnapshot.cs`, `SceneBuilderTests.cs`, and new `BeaconFadeTests.cs`, including above-halo and reflection gain checks. Added metadata for new scripts.

Target, gameplay, halo/core, and S3 remain unchanged.

All four assemblies pass [Roslyn compilation](/C:/Users/USER/orchestra-test/vr_project/EyesOnTheLight/Temp/Task09SourceCheck/results.json): **0 errors, 0 warnings**. Unity builds, test execution, and rendered snapshot verification remain for the orchestrator, as specified.