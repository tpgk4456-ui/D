# Task 16 implementation report

Implemented procedural audio, positioned obstacle warnings and impacts, peripheral threat
arrows, the S1 rolling barrel and bailing mission, and the Task 15 test repairs.
Changes are confined to the main EyesOnTheLight project and lowpoly_reels. No preview copy
was edited, no packages were added, and no external audio was downloaded.

## Gameplay and presentation numbers

| Feature | Values / behavior |
| --- | --- |
| Barrel unlock | 30 seconds of unpaused rowing play, then an absolute boat-roll crossing of 2 degrees |
| Barrel cadence | One at a time; 15-18 s cooldown plus next roll crossing, giving 15-20 s with the default 0.25 Hz rocker |
| Barrel warning / travel | 1.5 s warning, 1.6 s roll, then 0.65 s retreat; path stays behind the stern bench |
| Avoid / block | Head or calibrated lean offset >=0.25 m; any HandDeflector controller contact, with no velocity threshold; desktop Q/E or click |
| Barrel hit | Progress -0.05 once, 1 s model invulnerability, thud, and a 0.18 s camera impulse of at most 6 mm for this hit |
| Bailing unlock / rise | 40 s of unpaused play; +0.012 level/s; level clamped to [0,1] |
| Rowing efficiency | `1 - 0.5 * max(0, level - 0.3) / 0.7`: 100% through 0.3, 75% at 0.65, 50% at 1 |
| Bailing action | Grab wooden scoop, submerge inside hull to fill, carry outside x/z hull bounds to toss; each toss removes 0.08, with water visual, sound and spray |
| Desktop bailing | B starts a 0.6 s scoop/toss animation; paused animation resumes from its prior position |
| Scoop geometry | Six wooden cubes (72 triangles), plus a 12-triangle water visual; grabbable, kinematic and no throw on detach |
| Hull water | Tapered 8-triangle plane inside the hull; surface y=0.09..0.62 m |
| Story | S1_40/41/42, S1_50/51/52 and T1b/T1c in both languages; once-only event barks and completion hints; no game over |
| Pause | Rowing pause also gates barrel timers/motion/blocking/invulnerability and water rise/fill/toss/desktop animation; warning loops pause too |
| Peripheral arrows | Telegraphing threats beyond 35 degrees, distinct type colors, alpha fade at 6/s, 1.7 m from camera at viewport edge; shifts away from the active light target |
| World audio | 3D, logarithmic rolloff, min/max distance 3/70 m, no Doppler; warnings at the threat transform; effects survive obstacle destruction |
| Ambient / UI | S0/S3 calm, S1/S2 storm; rescue pad at ending; advance click, hint chime and quest completion chime; listener on camera in built scenes and desktop mode |

Volume constants and warning mappings live together in GameAudio. The existing obstacle
warning windows are retained; longer warning clips speed up slightly so their fade finishes
before activation stops the source. Floating debris retains its immediate solid blocking
behavior and has an assigned default clip without adding a warning delay.

## Audio generation and checks performed

Ran Blender 5.2.2's Python with numpy to generate all 21 requested WAVs. Ran the on-disk
validator and regenerated the same outputs to compare every SHA-256 hash. All matched.

- 44,100 Hz, mono PCM16; 21 files, 5,680,562 bytes total.
- Every file is non-silent and peaks at approximately -3.0004 dBFS (under -2.5 dBFS).
- Both endpoints are zero; all loop seam differences are exactly zero. The validator also
  checks adjacent samples around the loop seam. Effects use fades and loops use a smooth
  seam taper. These are waveform checks, not an in-engine listening assessment.
- Durations: ambience 20 s each, gust 1.8 s, wave roar 2.2 s, wall 3 s, charge 1.5 s,
  thunder 2.5 s, creak 1.2 s, barrel 1.5 s, rescue pad 2.5 s, plus the requested short cues.
- `Assets/_Project/Audio/sfx_validation.json` contains every duration, RMS, peak, seam and hash.
- ArtImport sets ambience to streaming Vorbis, barrel to compressed-in-memory Vorbis,
  short cues to PCM/decompress-on-load, mono, preserved sample rate, and normalization off.

## Source checks and tests

- Roslyn compiled Runtime, Editor, Tests.EditMode and Tests.PlayMode with warnings as
  errors: **0 errors / 0 warnings in all four assemblies**.
- Ran the actual NUnit model and dialogue-script sync methods in a standalone .NET runner:
  **43 passed / 0 failed**. Only Application.dataPath is adapted for the file-based sync
  fixture; Unity APIs are not emulated for the gameplay or UI tests.
- Added EditMode coverage for WAV headers/energy/peaks/seams/import settings, all five
  factory warning mappings, 90-degree/0-degree indicator visibility and light clearance,
  built-scene ambience/listeners/pattern clips, grabbable scoop/barrel wiring, and actual
  mission pause/resume and stationary-hand contact through public APIs (no SendMessage).
- Repaired localization layout setup using NewSceneMode.Single and scene cleanup/restore.
- Replaced fixed dialogue-advance counts in DesktopSmokeTests and SceneBuilderTests with
  bounded advance-until-closed checks. FullFlowSmokeTests already uses the skip API.
- Expanded sync parsing to support letter-suffixed hints; S1 now has 27 lines and 5 hints
  per language. The actual sync tests pass against both approved scripts.

Artifacts and rerun scripts: `Temp/Task16SourceCheck/check.cjs`, `results.json`, assembly
logs/response files, `pure.cjs`, and `pure-results.log`.

Unity could not run in this sandbox, as specified in the task. The full Unity EditMode and
PlayMode suites, rebuilt scene assets, actual import/playback behavior, snapshots and Windows
player builds remain the orchestrator's checks. SceneBuilder creates Resources/GameAudio.asset,
the tapered water mesh asset and the serialized scene wiring when the orchestrator rebuilds.

## Changed files

Paths below are relative to Assets/_Project unless otherwise stated; runtime folder labels
refer to Scripts/, and unqualified test names refer to Tests/EditMode/. New C# files include
stable .meta files; WAV importer metadata is left to Unity's AssetPostprocessor.

- `lowpoly_reels/make_sfx.py` (repository root); `Audio/` contains the 21 generated WAVs,
  validation JSON, README and folder metadata.
- Editor: `ArtImport.cs`, `SceneBuilder.cs`; added `SceneBuilder.Audio.cs` and
  `SceneBuilder.BoatMissions.cs`.
- Boat: added `BailingModel.cs`, `BailingController.cs`, `RollingBarrelModel.cs`,
  `RollingBarrel.cs`, `BarrelContact.cs`; edited `RowingModel.cs`, `BoatRocker.cs`,
  `BoatStoryController.cs`, `SwingingBoom.cs`, `Oar.cs`.
- Flow: added `GameAudioCatalog.cs` (catalog and shared GameAudio service),
  `CameraImpactShake.cs`; edited `DesktopMode.cs`, `WeatherController.cs`, `StormLightning.cs`.
- Obstacles: added `ThreatIndicator.cs`; edited `ObstacleBase.cs`, `ObstacleFactory.cs`,
  `FlyingDebris.cs`.
- Ending: `EndingSequence.cs`. Shore: `ShoreSceneController.cs` (knot pull sound).
- Story: `DialogueBox.cs`, `HintCard.cs`, `QuestLog.cs`, `README.md`.
- Resources: `Dialogue/en/S1.json`, `Dialogue/ko/S1.json`, `Strings/en.json`, `Strings/ko.json`.
- Tests: added `BoatMissionModelTests.cs`, `ObstacleAudioTests.cs`; edited
  `SceneBuilderTests.cs`, `LocalizationTests.cs`, `DialogueScriptSyncTests.cs`,
  `Tests/PlayMode/DesktopSmokeTests.cs`.
- Project-local verification artifacts under `Temp/Task16SourceCheck/` and this report.

Guidance read: using-unity, craft-game-floors and its game-audio reference, optimize-audio;
the task's proposal, both dialogue scripts and referenced runtime/editor/story sources.
Audio behavior/import choices were checked against the Unity 6000.6
[Audio Clip import reference](https://docs.unity.com/en-us/engine/6000.6/manual/audio/reference/class-audio-clip)
and [Audio Source documentation](https://docs.unity.com/en-us/engine/6000.6/manual/audio/reference/class-audio-source).
The task authorizes the mixer-free gain layer and assigns Unity/device verification to
the orchestrator; no editor installation, mixer authoring or visual score was attempted here.
