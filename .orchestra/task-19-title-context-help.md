# Task 19 — Title screen redesign + contextual control prompts (user playtest feedback)

Unity project: `vr_project/EyesOnTheLight`. Another Codex agent works **in parallel** on `Editor/SceneBuilder.Shore.cs` and the S0 landscape (task 20) — do not edit that file or the shore terrain. Your files: `Scripts/Flow/TitleMenu.cs`, `Scripts/Flow/DesktopMode.cs`, `Scripts/Flow/Localization.cs`, the title part of `Editor/SceneBuilder.cs`, `Editor/SceneSnapshot.cs`, `Resources/Strings/*.json`, new UI scripts under `Scripts/Flow/`, tests, `vr_project/PLAY_GUIDE.md`.

User feedback (verbatim, translated):
1. "The first title screen UI has text that is far too small and it's ugly. Make it pretty. On the game's opening thumbnail, choose the language, then 'Start', and the game begins."
2. "Don't list every key in the top-left. Show help only at the moment of interaction or when an interactable object is in front of you, e.g. 'Press E to pick up'."

## 1. Title screen
- Read `TitleMenu.cs` and how SceneBuilder creates it (`SceneBuilder.cs` ~line 107) and how SceneSnapshot uses it. Redesign it as a proper key-art title over the S0 opening view (the "thumbnail"): large game title "Eyes on the Light" (KO subtitle "빛을 바라보라" or the existing KO title string if there is one), a one-line subtitle "Matthew 14:22–33", then a **language choice** (two big pill buttons "English" / "한국어"; the selected one is highlighted, default English, switching re-localizes the screen immediately), then a large **Start** button. Optional small "Controls" line at the bottom (VR: "Point and pull the trigger" / desktop: "Click to select"), localized.
- Style: match the existing story UI (Noto Sans KR, warm gold accent `#E9C46A`-ish on dark translucent panels, rounded or bevelled pill shapes), generous sizes: title cap height ≥ 60 px and buttons ≥ 40 px text at 1280×720 / 60° FOV, crisp (same world-space canvas legibility approach as DialogueBox/HintCard — check how tasks 14/17 got crisp text). Soft fade-in of the title, button hover/selected states, fade-out on Start. Must work in VR (XR UI ray + trigger) and desktop (mouse click via `DesktopRig.Click`, which presses the Button under the screen centre — make sure both language buttons and Start are reachable, e.g. allow free cursor clicks while the title is shown, or keep crosshair-centre selection and lay the buttons out so they are easy to aim at). Keyboard shortcuts on desktop: ←/→ or 1/2 to choose the language, Enter/Space to start.
- Remove any older language toggle that duplicates this on the title; F10 still toggles the language in-game.
- SceneSnapshot: add `Title.png` and `Title_ko.png` snapshots.

## 2. Contextual prompts instead of the always-on key list
- `DesktopRig` currently draws a big help box top-left (`showHelp = true` by default, OnGUI). Make it **hidden by default**: show only a tiny unobtrusive "F1 Controls" tag for the first ~8 s of each scene (then gone; F1 still toggles the full list).
- Create one shared, nicely styled **interaction prompt** (bottom-centre above the dialogue area, or just below the crosshair; key cap glyph like a rounded box with "E" + action text, localized en/ko; must not overlap DialogueBox/HintCard) and drive it from context in every scene, desktop and VR (VR shows the controller button instead of the key, e.g. "Grip" / "Trigger"/"A"):
  - S0: task 18 already added `ShoreSceneController.DesktopPromptKey` ("[E] Pick up / Put down / Place in boat / Pull rope") and some HUD text in DesktopMode — reuse that, move it into the new prompt widget. Also boarding: "[Click] Board the boat" when looking at the boat and `CanBoard`.
  - S1: "[B] Bail water" while the bailing mission is active/water is rising; "[Click] Block the barrel" when a barrel threatens; "[Click] Choose the light" when `StormEvents.CanChooseLight`; rowing prompt if rowing needs input.
  - S2/S3: prompts for whatever the player must press there (look at the light is not a key — keep that in HintCards).
  - Show a prompt only while its action is actually possible; hide instantly otherwise.
- Keep the HintCard tutorials as they are.

## Tests
- EditMode/PlayMode tests: title language buttons switch Localization and Start begins S0; the help box is hidden by default; S0 prompt appears when facing the first oar within 2 m and disappears when turned away; S1 bail prompt shows during the bailing mission. Keep every existing test passing (FullFlowSmokeTests, Localization fit tests — add fit checks for the new strings).
- Roslyn source-check 0 errors / 0 warnings. Unity can't run in your sandbox — the orchestrator builds, tests, snapshots. Do not edit `_preview_copy`. Summarize changed files.
