Implemented Task 16. Changed-file list and gameplay details are in the [implementation report](/C:/Users/USER/orchestra-test/vr_project/EyesOnTheLight/.orchestra/task16-report.md).

- Generated and checked all 21 WAVs: mono 44.1 kHz PCM16, −3 dBFS, matching loop seams, deterministic hashes.
- Added 3D warnings, impacts, ambience, UI sounds, and peripheral indicators.
- Barrel starts after ~30 s; hits cost 0.05 progress with 1 s invulnerability.
- Bailing starts at 40 s; water rises 0.012/s, each toss removes 0.08, and desktop B animates for 0.6 s.
- Fixed dialogue sync, paging, and localization test setup.

Validation: **43 standalone tests passed; Roslyn reported 0 errors and 0 warnings across all four assemblies.** Unity tests, scene rebuilds, snapshots, and Windows builds remain for the orchestrator.