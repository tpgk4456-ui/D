# Task 15 — Compact story UI layout (keep the crisp text)

Task 14 fixed text legibility (keep font sizes/density as they are now: dialogue line font 56, speaker 48, advance 40, density 2.0), but the panels became far too big. Look at `vr_project/_preview_copy/.orchestra/snapshots/S0_dialogue.png`, `S0_dialogue_ko.png`, `S1_dialogue.png`, `S2_hint.png` (1280×720 player camera, ~60° vertical FOV).

Problems:
1. **S2: the HintCard and the bark panel together cover most of the view, including the light (Jesus) at the horizon centre** — gameplay-critical: the player must be able to look at the light while a hint/bark is visible.
2. The bark (one line) uses the full-size dialogue panel → huge empty dark area.
3. DialogueBox is too tall/wide (≈ 840 × 290 px in the snapshot) and sits at screen centre-low, covering the scene.

Targets (in the 1280×720 snapshot, camera looking straight ahead at the horizon):
- **HintCard**: compact, its **bottom edge at least ~14° above the eye line** (well above the horizon/light), max ~560 × 120 px, text 1–2 lines, auto-height to content (no fixed tall box).
- **Bark**: compact strip that sizes to its text (1 line ≈ 70–90 px tall incl. name tag on the left of the same line or a small tag above), positioned **≥ 18° below the eye line**, max width ~700 px.
- **DialogueBox**: positioned lower (centre ≈ 24–26° below eye line), max ~760 × 200 px for 2 lines, height fits content (name + up to 2 lines + advance indicator), wraps instead of growing wider.
- None of the story panels may overlap the light target's screen position in the S1 light scene or the S2 start view (add this as an assertion in the snapshot/text checks: light target viewport point not inside any visible story panel rect).
- Keep the lazy-follow behaviour, fonts, colours, localization and the text-fit tests (update the fixed areas accordingly; still no clipping).

Code: `Assets/_Project/Scripts/Story/StoryPanel.cs`, `DialogueBox.cs`, `BarkPlayer.cs`, `HintCard.cs`, `QuestLog.cs` (wrist view only if needed), snapshot checks in `Editor/SceneSnapshot.cs`, tests in `Tests/EditMode/LocalizationTests.cs` etc.
Note: the orchestrator added `if (this == null) { Localization.Changed -= …; return; }` guards to language-change handlers (LocalizedLabel, StoryDirector, ResultPanel, Subtitle, QuestLog) and enlarged the DialogueBox advance label to height 64 — keep these.

## Done when
Roslyn source-check 0 errors / 0 warnings (Unity can't run in your sandbox; the orchestrator builds, runs tests, snapshots). Edit only the main project `vr_project/EyesOnTheLight`. Summarize changed files and the final sizes/angles.
