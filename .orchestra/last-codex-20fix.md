Implemented all five fixes.

- **Inland height:** coarse, shallow interpolation left land near water level. Added seam samples and a stronger rise; probes now measure about **13.75 cm**.
- **Quest geometry check:** Z jitter inverted three triangles. Restricted jitter to X; geometry totals **5,608 rendered triangles**.
- **PhysX warning:** the collider reused huge horizon triangles. Added a separate collider with edges **≤250 m**.
- **Sunset test:** reading colors from an unreadable static batch caused the error. Runtime checks now inspect rendering state; EditMode retains source-color checks.
- **U+FFFD:** Mono/NUnit produced a false positive. Switched to ordinal character checks; all eight JSON resources passed strict UTF-8 auditing.

Changed: [SceneBuilder.Mainland.cs](vr_project/EyesOnTheLight/Assets/_Project/Editor/SceneBuilder.Mainland.cs), [MainlandSceneTests.cs](vr_project/EyesOnTheLight/Assets/_Project/Tests/EditMode/MainlandSceneTests.cs), [MainlandSunsetTests.cs](vr_project/EyesOnTheLight/Assets/_Project/Tests/PlayMode/MainlandSunsetTests.cs), [TitleContextTests.cs](vr_project/EyesOnTheLight/Assets/_Project/Tests/EditMode/TitleContextTests.cs), and [fix report](vr_project/EyesOnTheLight/.orchestra/task20-fix-report.md).

**Roslyn: 0 errors / 0 warnings. Standalone tests: 106 passed.** Unity execution remains for the orchestrator. Tasks 21/22 and `_preview_copy` are intact.