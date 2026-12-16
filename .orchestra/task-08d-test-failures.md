# Task 08d - resolve the EditMode failures after 08a/08b/08c

Read `task-08-common.md`. Results: `.orchestra/08-edit1.xml` (622 total, 12 failed). Another worker is editing the wave files right now: do NOT touch `StormWave*`,
`StormWaveTests.cs`, `build_08c_waves.py`, `Generated/Storm08c`, `StormLens.shader`, `StormRain*`, `Migration08c.cs`. The two StormWaveTests failures are theirs.
Never loosen a test to hide a real defect: for each failure decide "production bug" or "outdated/incorrect test" and say why.

Conductor's reading (verify it):
1. `BuiltScenesHaveAmbienceListenersAndAllFiveWarningAssignments`: the re-authored stages probably lost `parameters.telegraphSound`. Likely a PRODUCTION BUG: restore the existing warning
   sounds for every entry in an idempotent way in `Migration08a.cs` (scenes/assets are applied by the conductor running the migration; do not hand-edit scenes). FlyingDebris was
   removed on purpose, so the expected distinct type count becomes 4.
2. `SavedWalkingSceneHasCompleteRigStageAndRescueReferences`: S2 fog density is 0.009, the test limit 0.0045. Find who set it and why. Hazards must be seen at their
   spawn/warning distance. If it was deliberate typhoon haze, keep it and test the real requirement (visibility at the farthest warning distance, >= 60% contrast kept);
   otherwise restore it in the right migration/owner (if that is Migration08c, only write the needed change in your report).
3. `WalkingDecoration...`: the planks were removed on purpose; fix the expected counts to the real saved scene.
4. `S1RouteReveal...`: the new rain deliberately simulates locally with world velocity; confirm that rain looks right while the boat moves, then update the expectation.
5. `Boat08bTests` line 64: float tolerance. Line 221: `GetComponentInParent` on an inactive object; include inactive. Its target position should also use `LightRevealModel.BearingDegrees`.
6. `DodgeableHazardsTests`: exact Vector3 equality; use a distance < 1 mm.
7. `ObstacleSpawnerTests.ProgressRunNeverSpawns...` line 246 and `StormLook08cTests.DesktopKick...` line 46: EditMode does not call OnEnable/OnDisable on these components. Confirm
   that play mode behaves correctly, then drive the lifecycle explicitly in the tests like the other tests in this project do.
8. `SceneBuilderTests` around line 723: use `LightRevealModel.BearingDegrees` (the light now arrives 5.5 degrees left of the bow so that the mast does not hide it).
   Also check the PlayMode tests for the same assumption.

Done when: everything compiles offline (see how 08a/08c did it with the bundled csc), pure tests pass. Do NOT launch Unity. Do not commit.
Report: table failure -> cause -> fix, and which migration must be run again.
