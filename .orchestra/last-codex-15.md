Implemented compact, content-sized panels while preserving fonts 56/48/40, density 2.0, colors, localization, and lazy follow. Long text uses pages without shrinking.

Estimated maximum sizes at 1280×720 / 60° FOV:

| Panel | Size | Placement |
|---|---:|---|
| Hint | 506×117 px | Bottom +14° |
| Bark | 639×70 px | Top −18° |
| Dialogue | 687×153 px | Center −24° |

Changed `StoryPanel.cs`, `DialogueBox.cs`, `DialogueSequenceState.cs`, `BarkPlayer.cs`, `HintCard.cs`, `SceneSnapshot.cs`, `LocalizationTests.cs`, `SceneBuilderTests.cs`, `StoryModelTests.cs`, and [README.md](C:/Users/USER/orchestra-test/vr_project/EyesOnTheLight/Assets/_Project/Scripts/Story/README.md).

Added bilingual page-fit checks and S1/S2 light-target overlap assertions.

Validation: **Roslyn: 0 errors, 0 warnings across four assemblies. Model tests: 16 passed.** Unity tests and fresh snapshots remain orchestrator checks.