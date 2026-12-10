# Task 30 — S2: obstacles never appear; Jesus too close

Unity project `vr_project/EyesOnTheLight`. User playtest feedback on S2_WalkOnWater: "None of the 5 obstacle types appear. Jesus is too close — put Him farther away."

Parallel agents: task 28 (S0), task 29 (S1 boat section of SceneBuilder.cs ~380-505, Boat/*, BoatMissions), task 27 (Scripts/Flow/*). Stay in the S2 walking section of `Editor/SceneBuilder.cs` (~505-545, CreateJesus usage for S2), `Scripts/Obstacles/*`, `Scripts/Flow/WalkOnWaterDirector.cs`, `WalkingStoryController`, `Scripts/Core/*` locomotion if needed, Generated/Stages assets, S2 tests. If CreateJesus (shared) needs a parameter, add an optional one without changing S1/S3 behaviour.

## Facts
- Five types: FloatingDebris, FlyingDebris, SideWave, Lightning, WaveWall (ObstacleFactory.cs:32-110). Schedule is purely time-based (DefaultStageFactory.cs:9-30): Practice 0-40 s (one FloatingDebris at 5 s), DebrisField 40-110 s (FlyingDebris from 44 s), Storm 110-180 s (SideWave/Lightning from 113 s), WaveWall 180-220 s (185 s, 203 s), Arrival 220-240 s. WalkOnWaterDirector.Init replaces the builder's stage assets with DefaultStageFactory.Create() (WalkOnWaterDirector.cs:58-59).
- Light/target at (0,1.7,60) (SceneBuilder.cs:510, lightDistance 60 at :540); arrival within 1.5 m; walking ~1.8 m/s with spring windup (~8 s walking per 2 s winding). Players arrive in ~35-60 s, so FlyingDebris/SideWave/Lightning/WaveWall practically never spawn; arrival stops the spawner.

## Do
1. Make every one of the five obstacle types reliably appear in every run, regardless of walking speed: drive the stage schedule by walk progress (distance covered toward the light, e.g. sections at 0-12%, 12-35%, 35-60%, 60-85%, 85-100%) instead of / in addition to elapsed time, and guarantee each type at least once (WaveWall before the final approach). Do not let the player outrun hazards: e.g. obstacles spawn relative to the player's current position ahead of them; if the player reaches a section boundary while its mandatory obstacle hasn't resolved, hold forward progress or spawn it immediately. Keep telegraph sounds/indicators, the sink/rescue, fear and existing tuning feel; keep pause-during-dialogue behaviour. Make sure the stage assets in Generated/Stages are either actually used or removed so they don't mislead (say which).
2. Put the light/Jesus farther away: e.g. 100-120 m instead of 60 m (pick a value giving a ~2-3 minute walk with all five sections, tune walking/spring if needed), scale the halo/column/reflection so it reads at that distance (it was sized for 60 m), update fog/far clip, the "near light" bark distance and any rescue/direction logic that assumes 60 m. S3 framing unchanged.
3. Verify the opening dialogue → Begin() path can't leave the spawner idle (e.g. if the player skips dialogue quickly, or a dialogue opens mid-run and closes).

## Tests
- PlayMode (desktop, real Space/Q/E/Ctrl input pattern from existing S2 tests): walking continuously to the light at max speed encounters all five obstacle types at least once; a fast skip of the opening still starts spawning; arrival only after the WaveWall. EditMode: S2 light distance in [100,120] m, halo reads at the new distance, stage mapping covers 0-100% progress with all five types.
- Keep all other tests passing. Roslyn 0/0. Unity can't run in your sandbox. Don't edit `_preview_copy`/`Builds`. Apply unity-level-design / unity-testing guidance. Short summary.
