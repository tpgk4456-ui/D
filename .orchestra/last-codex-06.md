Implemented the scene fixes. `lowpoly_reels/` and `.orchestra/art_v2` were untouched.

Changed files under `Assets/_Project/`:

- `Editor/SceneBuilder.cs`, `SceneSnapshot.cs`, `EyesOnTheLight.Editor.asmdef`
- `Scripts/Flow/Billboard.cs`, `DesktopMode.cs`
- `Scripts/Flow/StormLightning.cs`, `StormLightning.cs.meta`
- `Scripts/Flow/DecorativeMotion.cs`, `DecorativeMotion.cs.meta`
- `Tests/EditMode/SceneBuilderTests.cs`
- `Tests/PlayMode/DesktopSmokeTests.cs`

Positions `(x, y, z)`, in metres:

| Scene | Placement |
|---|---|
| S0 | Disciples B/D at `(-1.3, ground, 5.4)` / `(0.2, ground, 5.4)`; sand contact heights approximately `0.442` / `0.088` |
| S1 | Lightning visual centre `(32, 29, 100)`; BowSplash boat-local `(0.9, 0.65, 4.1)` |
| S2 | WaveWall `(-9, 0, 18)`, yaw `−90°`; Barrel `(6, 0.12, 12)`; Plank `(-4, 0.04, 8)` |
| S2 light | Target remains `(0, 1.7, 60)`; halo centre `(0, 2.7, 60.35)`; column centre `(0, 2.6, 60.5)` |
| S3 | Target `(0, 1.7, 3)`; torso centred horizontally; face framing anchor at `y = 1.82` |

All four assemblies passed Roslyn compilation with **zero warnings/errors**. Scripts, compiler outputs, logs, and backups are under [Temp/Task06SourceCheck](/C:/Users/USER/orchestra-test/vr_project/EyesOnTheLight/Temp/Task06SourceCheck). Unity execution, tests, and snapshots remain for the orchestrator.