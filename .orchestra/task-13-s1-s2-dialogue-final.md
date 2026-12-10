# Task 13 — S1/S2 dialogue wiring, test tooling, final polish

Project `C:/Users/USER/orchestra-test/vr_project/EyesOnTheLight`. Builds on Task 11 (shared story systems, `Assets/_Project/Scripts/Story/README.md`) and Task 12 (S0 gameplay; see `.orchestra/last-codex-12.md`).
**Read first:** `vr_project/story/dialogue_script.md` — sections **Scene 1** and **Scene 2** (lines, modes [대화]/[자동]/[도움], trigger conditions, completion conditions). Text must match the script exactly.
Relevant code: `Editor/SceneBuilder.cs` (`CreateBoat`, `CreateWalking`, `CreateEnding`), `Scripts/Boat/StormEvents.cs` (currently `subtitle.Show("유령이다!")`/`("오라")`), `BoatProgress`/`RowingModel`, `SwingingBoom`, `Scripts/Flow/WalkOnWaterDirector.cs`, `Scripts/Obstacles/*` (`ObstacleSpawner`, `ObstacleEvents`, `StageSection`, `RunStats`), `Scripts/Core/WindUpGauge.cs`, `FearLookDetector.cs`, `SinkRescueController.cs`, `ArmSwingLocomotion.cs`, `Scripts/Ending/ResultPanel.cs`, `Scripts/Flow/DesktopMode.cs`.

## 1. Data
Author `Resources/Dialogue/S1.json` and `S2.json` (same schema as S0.json) with every S1_xx / S2_xx line and hints T1–T3, T4–T14 from the script. `{왼쪽/오른쪽}` placeholders: support a `{side}` token filled at runtime. Extend the script↔data sync test to S1 and S2.

## 2. Scene 1 wiring
- S1-A opening dialogue plays on scene start; **while it is open, rowing progress, headwind decay, the 90 s StormEvents timer and the swinging boom are paused**. Then hint T1 (complete when progress first rises 10%).
- S1-B barks at progress 25/50/75% and "pushed back > 5 s" (once).
- S1-C first boom warning → bark S1_20 + hint T2; first successful duck → S1_21; first hit → S1_22; complete T2 on first dodge or hit; later warnings bark S1_20 with 1/3 chance.
- S1-D: when the light sequence starts (progress 1 or 90 s): stop rowing/boom, dialogue S1_30–S1_35 (replace the old subtitle calls; S1_32 speaker = both 안드레·야고보 → show name "안드레 · 야고보"), then hint T3 + enable selecting the light; 4 s without selecting → bark S1_36; on select → dialogue S1_37 then `SceneFlow.GoTo(S2)`.

## 3. Scene 2 wiring
- S2-A dialogue before the spawner/timer starts (`WalkOnWaterDirector` must start the run only after it closes; gauge/sink paused during dialogue).
- Practice section tutorials T4→T5→(S2_10)→T6 (first time spring < 30%)→T7+S2_11 (first floating debris ahead) with the script's completion conditions; re-show T5 if spring is full and the player hasn't walked for 8 s.
- Section-based lines: flying debris first warning (S2_20 with side + T8; first deflect S2_21; first hit S2_22), storm section start S2_30, first side wave T9 + S2_31(side), first lightning T10, first fear-look S2_32 + T11, wave wall warning S2_40 + T12, passed S2_41, first sinking S2_50 + T13, first rescue S2_51, ~8 m from Jesus S2_60 + T14. Hook into existing events (`ObstacleEvents`, spawner section changes, `SinkRescueController.OnSinking/OnRescued`, `FearLookDetector`); add small events where missing rather than polling ad-hoc.
- Lines spoken from the boat: name tag "안드레 (배에서)" / "야고보 (배에서)".

## 4. Scene 3
- Result panel: show the badge "🧺 열두 바구니" (text only if emoji unsupported by the font — use "[열두 바구니]") when the S0 optional basket quest flag from Task 12 is set. Ending subtitle uses the Korean font.

## 5. Test tooling (dev builds + editor only: `Debug.isDebugBuild || Application.isEditor`)
- **F5/F6/F7/F8** jump to S0/S1/S2/S3 via SceneFlow; **Tab** skips the current dialogue sequence (fires onComplete); **F9** completes the current scene's objective (S0: quests done → departure prompt; S1: progress = 1; S2: teleport the player 3 m in front of Jesus); show these keys in the DesktopMode F1 help.
- **Full-flow PlayMode smoke test** `FullFlowSmokeTests`: load S0 in desktop mode, start, skip dialogues, complete S0 via the debug API, select the boat → S1 loads; skip/complete → light select → S2; complete → S3 loads and the result panel appears. Assert no exceptions/errors in the log and each scene's dialogue box closes (no softlock). Keep runtime reasonable (< 90 s; use fast fades in test mode).
- `Editor/BuildWindowsDesktop.cs`: keep `Run()` (release → `Builds/Windows/`) and add `RunDevelopment()` (BuildOptions.Development → `Builds/Windows_Dev/EyesOnTheLight.exe`) so testers get the debug keys; both log `WINDOWS_BUILD_COMPLETE <path>` / fail loudly on errors.
- Write `vr_project/PLAY_GUIDE.md` (Korean, for testers/teammates): how to run the Windows build (`EyesOnTheLight/Builds/Windows/EyesOnTheLight.exe`), desktop controls per scene, VR controls per scene (Quest via Link/Air Link with the PC build; standalone Quest APK needs Android Build Support which is not installed), dev shortcuts, scene list and what each tests, known limitations.

## 6. UI snapshots (so the orchestrator can check Korean text rendering)
Extend `SceneSnapshot.cs`: `S0_dialogue.png` (S0 after Begin: dialogue box open on S0_02 with typewriter completed, quest log visible), `S1_dialogue.png` (S1 opening dialogue open), `S2_hint.png` (S2 with hint card T4 shown and a bark visible). Render from the player camera.

Note: Task 12 (S0) was finished by the orchestrator (fixed the PlayMode asmdef XRI reference and `ShoreWalkArea.Walk` ignoring the sand/own-rig/initial-overlap hits). Current state: BuildAll OK, EditMode 228/229 (1 graphics-only skip), PlayMode 4/4.

## Done when
Roslyn source-check 0 errors / 0 warnings; existing tests keep passing logically. Unity can't run in your sandbox — the orchestrator builds, runs EditMode/PlayMode, snapshots and the Windows build. Edit the main project only (not `_preview_copy`, not `lowpoly_reels`). Summarize changed files and any script lines you could not map to a game event (and why).
