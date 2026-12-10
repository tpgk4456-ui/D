Implemented task 18. Overlapping dynamic props with gravity disabled caused the upward drift. Props now rest kinematically and use gravity when released. Added forgiving E targeting, localized prompts, and updated help.

Changed: `ShoreItem.cs`, `ShoreSceneController.cs`, `SceneBuilder.Shore.cs`, `DesktopMode.cs`, both Strings JSON files, `DesktopSmokeTests.cs`, and `PLAY_GUIDE.md`.

Roslyn: **0 errors, 0 warnings** across four assemblies. Six PlayMode regressions added; Unity test and build execution remains with the orchestrator.