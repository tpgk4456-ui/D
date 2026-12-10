# Task 30 — S2 obstacles and distance

- S2 sections now cover 0–12%, 12–35%, 35–60%, 60–85%, and 85–100% of the route. The first encounter of each of the five types is required. Required encounters trigger by time or distance; repeated hazards retain their original time cadence. Pending triggers constrain large forward steps, moving required encounters hold forward travel through completion, and section boundaries wait for required resolution. Lateral dodges and backward rescue displacement remain available. Cancelled required encounters retry.
- Arrival and the near-light tutorial require all five types, including a completed WaveWall before the final approach. Existing obstacle factories, telegraphs, damage, fear, sinking/rescue, and dialogue pause behavior remain in use.
- Jesus/light is 110 m away in both the builder and saved S2 scene. S2 walking scale is 0.8 (1.2 m/s desktop maximum), targeting roughly two minutes with winding/encounter windows. The halo still subtends 7 degrees; column/core/reflection scale with distance, fog density is 0.0045, camera far clip is 1400 m, and near-light bark distance is 12 m. Rescue/direction logic already derives directions from the target. S1/S3 keep the shared CreateJesus defaults.
- **Generated/Stages is retained and actually used.** The director no longer replaces populated stage references. In-memory defaults are only a fallback for standalone rigs. Generated assets and their builder save path include the progress ranges and required flags.
- Opening completion starts the spawner before unpausing participants; explicit initialization state avoids reinitializing asset-backed schedules. Added fast-skip and mid-run dialogue pause/resume coverage.
- Preserved F9 via one localized call in DebugSceneControls.cs and an editor/development-only spawner shortcut. Normal play cannot use this bypass. Other shared edits are confined to S2 builder code, optional beacon sizing, stage serialization, and S2 test assertions. No strings, PLAY_GUIDE, _preview_copy, or Builds edits.

Validation:

- Task-30-only source snapshot over the pre-parallel HEAD: **Roslyn 0 errors / 0 warnings** for Runtime, Editor, EditMode, PlayMode, release player and development player variants. Results: `Temp/Task30IsolatedCheck/results.json`.
- **115 standalone NUnit regression cases passed, 0 failed** (`Temp/Task30IsolatedCheck/standalone-results.json`).
- Saved-asset checks passed: contiguous 0–100% mapping, exactly one required entry per type, saved 110 m target/tuning, and 7.00000002° halo.
- Added EditMode coverage for asset reuse, proximity-only arrival rejection, huge forward steps, required encounter completion, cancellation retry, lateral/backward movement, and pause. Added real desktop Space/Q/E/Ctrl PlayMode walking and fast opening/mid-run dialogue regressions. Updated existing S2 geometry expectations.
- Scoped `git diff --check` passes. Unity execution is unavailable in this sandbox; the orchestrator must rebuild and run EditMode/PlayMode tests and graphics checks.
- Shared-tree Runtime/Editor compile clean at the latest check; EditMode compilation still catches the parallel S1 refactor's removed BailingModel/BailingController references in BoatMissionModelTests and S1 portions of SceneBuilderTests. Those were left to task 29. Re-run `Temp/Task30SourceCheck/check.ps1` after the parallel edits settle.
