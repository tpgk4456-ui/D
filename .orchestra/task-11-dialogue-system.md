# Task 11 — Dialogue box, barks, hint cards, quest log (shared runtime systems)

Project `C:/Users/USER/orchestra-test/vr_project/EyesOnTheLight` (Unity 6000.6.2f1, URP, XRI 3.6, uGUI). Runtime asm `EyesOnTheLight.Runtime`, scripts under `Assets/_Project/Scripts`.
**Read first:** `vr_project/story/dialogue_script.md` (whole file; the "표기" section defines [대화]/[자동]/[도움]). Existing helpers to reuse: `Scripts/Flow/Subtitle.cs` (camera-following world text), `WorldSpaceUI.cs` (world canvas + `TrackedDeviceGraphicRaycaster` buttons), `DesktopMode.cs` (desktop test mode: mouse look + keys), `SceneFlow.cs`.
Korean font: `Assets/_Project/Art/Fonts/NotoSansKR.ttf` (OFL, already added). All new UI text must use it (legacy `UnityEngine.UI.Text` with this dynamic font is fine). Also switch the existing `Subtitle`, `TitleMenu`, `ResultPanel` text to it (loaded via a single `UiFont` helper; keep a fallback to LegacyRuntime if missing).

This task builds the **systems + data format only**. Scene wiring for S0 is the next task (another agent). S1/S2 wiring comes later — design the API so they can use it too.

## 1. Data: `Assets/_Project/Resources/Dialogue/<scene>.json`
- Schema (document it in a comment in the loader): `{ "speakers": { "<id>": { "name": "안드레", "color": "#E05A4B" } }, "lines": [ { "id": "S0_01", "speaker": "narration", "text": "...", "mode": "dialogue|bark" } ], "hints": [ { "id": "T0-1", "text": "...", "desktop": "WASD" } ] }`. Speaker ids: `peter, andrew, james, john, matthew, jesus, narration` with the colours/names from the script's character table (narration grey, no name label or "내레이션").
- Author **`S0.json` fully** from the Scene 0 section of the script (all S0_xx lines incl. the 3 look-around lines — give them ids `S0_30` 요한/언덕, `S0_31` 마태/산길, `S0_32` 베드로/물가 — plus info card text as hint `INFO-galilee`, and hints T0-1…T0-5). Text must match the script exactly.
- `DialogueDatabase` loader (pure C#, testable) with lookup by id, and **an EditMode test that parses `dialogue_script.md` S0 tables and verifies every S0 id/text exists in S0.json** (so script ↔ data stay in sync). The md path is `../story/dialogue_script.md` relative to the project folder; skip with Assert.Ignore if missing.

## 2. `DialogueBox` (the [대화] window)
- World-space panel shown **low in the view** like a game dialogue window: ~2 m in front, centre ~22° below eye line, lazy-follows the head yaw (slerp, like `Subtitle`), ~1.1 m wide; dark translucent rounded panel, speaker name tag in the speaker colour, text 2 lines max with typewriter reveal (~30 chars/s), a small "▶ A" / desktop "▶ Enter" advance indicator.
- `PlaySequence(string[] ids, Action onComplete)`. Advance: first press completes the typewriter, second goes to next line. Inputs: XR right-hand primary button (A) via `XRInputButtonReader`/Input System action (`<XRController>{RightHand}/primaryButton`), and keyboard Enter (desktop). While a dialogue sequence is open, expose `IsOpen` and raise `OnOpened/OnClosed` events so scenes can pause gameplay timers.
- Must not block XR ray UI elsewhere; no colliders that interfere with grabbing.

## 3. `BarkPlayer` (the [자동] lines)
- `Bark(string id)` shows a compact one-line version (speaker tag + text) in the same box position if no dialogue is open; auto-hides after `2.2 s + 0.06 s/char`; queues up to 2, drops older duplicates; `BarkOnce(id)` helper that remembers ids already played this scene.

## 4. `HintCard` (the [도움] tutorial cards)
- Upper-centre of view (~2 m, ~12° above eye line), lazy-follow, warm yellow border, icon slot (simple procedural icons are fine: stick, grip, trigger, button, keyboard), main text + small desktop-key line when `DesktopMode` is active.
- `Show(hintId)`, `Complete(hintId)` (fade out + small check-mark), `IsShowing`. One card at a time; queue others. `ShowOnce` semantics like BarkOnce.

## 5. `QuestLog`
- Model (pure C#, testable): quests with id, title, optional/required, progress (n/m), state (locked/active/done), `OnChanged` event.
- VR view: small panel attached to the **left controller/wrist** that becomes visible when the left palm/controller faces the head (dot > 0.6) — plus always visible briefly (3 s) when a quest updates. Desktop: a top-left panel (render it from `DesktopMode` OnGUI or a screen-space canvas only in desktop mode). Done items get a check and strike/colour change.

## 6. `StoryDirector` base helper (optional but useful)
Small component that holds references (`DialogueBox`, `BarkPlayer`, `HintCard`, `QuestLog`) found/created per scene, so scene scripts call `StoryDirector.Instance.Bark("S0_10")`.

## Tests (EditMode; never use SendMessage)
DialogueDatabase parse + script sync test; DialogueBox sequence logic (advance completes typewriter then next, onComplete fires once) via a pure state class; BarkPlayer queue/once rules; QuestLog progress/lock/complete events; HintCard queue/once rules.

## Done when
Roslyn source-check (same approach as Tasks 04/06–09, outputs under `Temp/`) compiles all assemblies with 0 errors / 0 warnings. Unity can't run in your sandbox (no license) — the orchestrator builds and runs tests. Do NOT edit `SceneBuilder.cs` scene creation for S0 (only add minimal shared hooks if unavoidable) and do not touch `lowpoly_reels/`. End with a summary of the public API (classes + key methods) for the next task.
