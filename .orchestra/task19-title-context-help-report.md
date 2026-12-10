# Task 19 — completed implementation

Finished the interrupted title/context-help implementation. The title retains the S0 opening view, Noto Sans KR, bevelled gold panels, large English/Korean language pills, immediate localization, selected/hover states, keyboard shortcuts, and title fades. Added a regular mouse raycaster alongside the tracked XR raycaster and free-cursor desktop handling. Enlarged text regions using the supplied Noto Sans KR line metrics; capture validation enforces 60 px title capitals and 40 px button capitals at 1280×720 / 60° FOV.

The full controls list is hidden initially. F1 toggles it, and the small localized controls tag expires after eight seconds per scene. A shared world-space InteractionPrompt replaces the old shore-only IMGUI cue. It uses separate gold keycap/action regions, current gameplay gates and XR hover/grab state, and clears immediately when unavailable. It covers shore items, rope and boarding; boat rowing, bailing, barrel blocking, boom ducking and light selection; water walking, ducking, leaning and nearby debris deflection; and result-button selection. Dialogue suppresses prompts; projected bounds keep prompts clear of HintCard/dialogue/bark panels. Existing HintCard scripts and content were preserved. Initially hidden shore items are included for later XR prompts.

Added all missing title and prompt strings, including `title_korean`, in both UTF-8 tables. Snapshot tooling now produces `Title.png` and `Title_ko.png` without changing saved language preferences.

Changed files (relative to the Unity project):

- `Assets/_Project/Scripts/Flow/TitleMenu.cs`
- `Assets/_Project/Scripts/Flow/DesktopMode.cs`
- `Assets/_Project/Scripts/Flow/InteractionPrompt.cs` and `.meta` (new)
- `Assets/_Project/Editor/SceneBuilder.cs` (shared prompt creation only)
- `Assets/_Project/Editor/SceneSnapshot.cs`
- `Assets/_Project/Resources/Strings/en.json` and `ko.json`
- `Assets/_Project/Tests/EditMode/TitleContextTests.cs` and `.meta` (new)
- `Assets/_Project/Tests/PlayMode/TitleContextPlayTests.cs` and `.meta` (new)
- `../PLAY_GUIDE.md`

Validation performed in this sandbox:

- Roslyn source compilation of Runtime, Editor, EditMode tests and PlayMode tests: **0 errors, 0 warnings**. Source discovery includes new files rather than relying on stale generated project source lists.
- Localization audit: **87 keys per language**, 73 referenced/static-or-enum keys checked, no missing keys, no table differences and no corrupt/placeholder translations.
- Standalone NUnit model suite: **99 passed, 0 failed**.
- New compiled Unity regression tests cover title pointer hits on all three buttons, immediate language/selection updates, fade/start into S0, hidden-by-default help, oar prompts at 2 m and when turned away, bailing availability/busy/pause states, bilingual title/prompt fit and panel separation.

Reproducible validation artifacts and commands are under `Temp/Task19SourceCheck/`: `check.ps1`, `results.json`, `audit-localization.js`, `localization-audit.json`, `Runner.csproj`, and `standalone-results.json`. The pre-resume copies of modified Unity files are under `Temp/restore/task19-resume/`.

As specified by the brief, Unity scene generation, actual EditMode/PlayMode execution, rendered snapshots and Windows builds remain for the orchestrator: run `BuildAll.Run`, both test suites (including FullFlowSmokeTests), `SceneSnapshot.Run`, then release/development builds. No Unity execution or rendered review was claimed here.

No edits were made to task 20's `SceneBuilder.Shore.cs`/S0 terrain, task 22's character-expression work, or `_preview_copy`.

Applied Unity skills and read the uGUI/visual-design guides plus the installed package's `UICanvas.md`, `script-CanvasScaler.md`, `InputModules.md`, and `UIBasicLayout.md`. Kept the existing uGUI/world-space approach and added no packages.
