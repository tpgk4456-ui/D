Implemented Task 11 with full S0 data, Korean font support, shared UI systems, and tests. `lowpoly_reels/` and `SceneBuilder.cs` were untouched.

Validation: all four assemblies compile with **0 errors / 0 warnings**; **11 pure model and script-sync tests pass**. Unity visual/input checks remain for the licensed orchestrator.

Public API:

- `DialogueDatabase`: `Parse`, `GetLine`, `GetSpeaker`, `GetHint`.
- `DialogueBox`: `PlaySequence`, `Advance`, `Cancel`, `IsOpen`, `OnOpened/OnClosed`.
- `BarkPlayer`: `Bark`, `BarkOnce`.
- `HintCard`: `Show`, `ShowOnce`, `Complete`, `IsShowing`.
- `QuestLog.Model`: `Add`, `Activate`, `SetProgress`, `AddProgress`, `Complete`, `OnChanged`.
- `StoryDirector.Instance`: scene-owned access to all services and convenience methods.

[API guide and integration examples](/C:/Users/USER/orchestra-test/vr_project/EyesOnTheLight/Assets/_Project/Scripts/Story/README.md).