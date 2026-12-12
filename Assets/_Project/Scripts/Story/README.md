# Shared story systems (Task 11)

All story classes are in `EyesOnTheLight.Story`, in `EyesOnTheLight.Runtime`.
These are runtime-created uGUI views. No scene or SceneBuilder wiring is included.

## Scene integration

```csharp
using EyesOnTheLight.Story;

var story = StoryDirector.Instance; // finds/creates services in the active scene
// S0_Lakeshore resolves Resources/Dialogue/<en|ko>/S0.json automatically on first use/Start.
// Explicit setup also works: story.Configure(database, head, leftController);
story.Dialogue.OnOpened += PauseSceneTimers;
story.Dialogue.OnClosed += ResumeSceneTimers;
story.PlaySequence(new[] { "S0_01", "S0_02", "S0_03", "S0_04", "S0_05", "S0_06" }, BeginQuests);
story.BarkOnce("S0_10");
story.Hints.ShowOnce("T0-1");
story.CompleteHint("T0-1");
```

Subscribe before starting dialogue; unsubscribe when the scene controller is destroyed.
The systems do not modify `Time.timeScale`, locomotion, or gameplay timers. Scenes own
those decisions using `IsOpen` and the events. UI typing, bark duration, hint fades, and
the quest update flash use unscaled time, so they continue while scene gameplay is paused.

S0, S1 and S2 data are supplied. Each scene owns its services and once-memory; there
is no persistent story singleton. SceneBuilder wires `BoatStoryController` in S1 and
`WalkingStoryController` in S2. Rebuild the generated scenes with BuildAll after code changes.

S1 gates `BoatSpeedModel.Paused`, swing sampling, visual oars/arms and the 120-second
StormEvents clock through dialogue open/close callbacks. BoatTravel translates Boat Root
from (0, 0, -100) along +Z by BoatProgress.Distance over a 160 m route. Only the Rocking Hull
child tilts; the XR rig remains level. Goal/timeout cuts rowing thrust and glides to rest in
two unpaused seconds; dialogue freezes that glide too. Rain, spray, audio and the hull mask
follow the boat. Speed drives bow/side foam and a wind_gust loop. The light is anchored to
the boat's position when rowing ends, fades at 120 m, then approaches to 28 m
before playing S1_30–S1_35; completing that sequence unlocks T3 and selecting the light plays
S1_37. Its completion transitions to S2. BoatProgress owns the active rowing run timer.

S2 pauses gauge, sink, locomotion, spawner and director before the opening. Only the opening's
completion calls `WalkOnWaterDirector.Begin()`. The initial spring is 50% so T4 teaches winding.
Tutorials use gauge/focus changes, actual locomotion distance, spawner section changes,
obstacle warning/deflection/passage, fear onset, sink/rescue, and near-light/arrival events.
Cancelled obstacles never count as passed; deflection is distinct from debris merely missing.
The script does not give explicit closing conditions for T8–T14: T8 closes on deflect/hit/pass,
T9/T10 on obstacle resolution, T11 on looking back at the light, T12 on wall passage (including
after a hit), T13 on rescue, and T14 on arrival. T6 closes when rewound to full.

`DebugSceneControls` is installed only for Editor/development players. Its `SkipDialogue`,
`CompleteObjective` and `Jump` methods share the keyboard path with `FullFlowSmokeTests`.
`FastTransitions` is a guarded test option; normal play keeps the original fades.

## Public API

| Class | Main entry points |
|---|---|
| `DialogueDatabase` | `Parse(json)`, `GetLine(id)`, `GetSpeaker(id)`, `GetHint(id)`, `TryGetLine`, `TryGetHint`; immutable `Lines`, `Speakers`, `Hints`. The schema is documented in its loader. Hint `icon` is an optional extension (`stick`, `grip`, `trigger`, `button`, `keyboard`). |
| `DialogueBox` | `Configure(database, head)`, `PlaySequence(string[] ids, Action onComplete = null)`, `Advance()`, `Skip()`, `Cancel()`, `IsOpen`, `OnOpened`, `OnClosed`, `charactersPerSecond` (30 by default). First advance reveals the current line; the next advances. `Skip` closes the current sequence and fires its completion once. Empty sequences complete immediately. Replacing/cancelling discards the old callback. |
| `BarkPlayer` | `Configure(database, dialogue, head)`, `Bark(id)`, `BarkOnce(id)`, `BarkOnce(id, side)`, `CurrentId`. The side overload resolves `{side}` to `왼쪽`/`오른쪽` per queued line without changing the database. One visible bark plus two pending; overflow evicts the oldest pending bark. Repeating a pending ID moves it to the back; repeating the visible ID is ignored. Dialogue hides/pauses a current bark and delays queued barks. Duration is `2.2 + 0.06 * text.Length` seconds. |
| `HintCard` | `Configure(database, head)`, `Show(id)`, `ShowOnce(id)`, `Complete(id)`, `IsShowing`, `CurrentId`. One visible card, FIFO pending cards. Completing the current card shows a check and fades for 0.45 seconds before promoting the next. Completing a queued card removes it. Ordinary `Show` can repeat reminders. |
| `QuestLogModel` | `Add(id, title, target = 1, optional = false, locked = false)`, `Activate(id)`, `SetProgress(id, n)`, `AddProgress(id, amount = 1)`, `Complete(id)`, `Get(id)`, `TryGet`, ordered `Quests`, `OnChanged(Action<Quest>)`. Locked quests ignore progress, progress clamps to 0..target, completion is terminal. Every real mutation raises one event; no-ops raise none. Dependencies/unlocking belong to scene code. |
| `QuestLog` | `Model`, `Configure(head, leftWrist)`, `IsVisible`, `localPalmNormal` (controller local up by default), `IsPalmFacingHead(normal, direction)`. Auto-finds `Left Controller` under the camera rig if no wrist is supplied. VR appears for palm/head dot > 0.6 and for 3 seconds after updates. Desktop uses a top-left screen canvas. Done rows have a check and green text. |
| `StoryDirector` | `Instance` / `EnsureInstance()`, `Configure(database, head, leftWrist)`, `LoadScene(resourceKey)` (loads dialogue data only), `Database`, `Dialogue`, `Barks`, `Hints`, `Quests`; shortcuts `PlaySequence`, `Bark`, `BarkOnce`, `ShowHint`, `CompleteHint`. Services are discovered/created in the director's scene. |
| `DialogueSequenceState` | Pure sequence/typewriter state: `PlaySequence(lines, callback)`, `Tick(seconds, charsPerSecond)`, `Advance`, `Cancel`, `Current`, `VisibleText`, `IsOpen`, `IsRevealing`, open/close events. |
| `BarkQueueState`, `HintQueueState` | Pure queue/once rules: `Enqueue(id, once)`, `TryStartNext()`, `Complete(id)`, `CurrentId`, `PendingCount`, `HasSeen`, `Clear()`. Once blocks both pending duplicates and previously displayed/completed IDs. Evicted, undisplayed barks can be requested again. |

```csharp
var quests = story.Quests.Model;
quests.Add("Q1", "quest_oars", target: 2);
quests.Add("Q2", "quest_rope", locked: true);
quests.Add("Q3", "quest_basket", optional: true);
quests.OnChanged += quest => {
    if (quest.Id == "Q1" && quest.State == QuestState.Done) quests.Activate("Q2");
};
quests.AddProgress("Q1");
```

All views are non-interactive: no colliders, raycasters, or raycast-target graphics.
Advance input is an owned Input System action bound to right-hand XR primary (A),
Enter, and numpad Enter; it is enabled/disabled/disposed with the dialogue component.

`EyesOnTheLight.Flow.UiFont.Default` loads a Resources settings asset referencing the
original `Art/Fonts/NotoSansKR.ttf`, with `LegacyRuntime.ttf` as fallback. `UiFont.Apply`
updates an existing subtree, including inactive text. WorldSpaceUI, Subtitle,
TitleMenu, and ResultPanel share this font path.

## Verification

EditMode fixtures: `StoryModelTests` (database, sequences, bark/hint queues, quests),
`DialogueScriptSyncTests` (all S0 tables, look-around lines, hints, speaker names/colors),
and `StoryUiTests` (Korean font, ray/grab pass-through, dialogue/bark priority, wrist dot).
The sync fixture now checks every S1/S2 ID, mode, exact text, hint and speaker tag/color too.
`FullFlowSmokeTests` covers S0→S3, opening pauses, debug completion, dialogue skip callbacks,
selection gates, no open dialogue softlocks and the visible result panel with no error logs.
The sync fixture ignores the test when `../story/dialogue_script.md` is absent.

Current Roslyn source checks and a standalone run of the actual pure NUnit test methods live
under `Temp/Task13SourceCheck`. Unity rendering, input, and full EditMode/PlayMode
execution require the orchestrator's licensed Editor.

## Localization and world-space legibility (Task 14)

`Flow.Localization` uses the task's JSON string tables (`Resources/Strings/en.json`,
`ko.json`), with English as the first-launch default and `EyesOnTheLight.Language`
in PlayerPrefs for later launches. The S0 language button and the persistent `LanguageInput`
F10 handler share `Localization.Toggle()`; F10 is available in release builds in every scene.
No new package or font is required. `LocalizedLabel` stores a serialized key so button labels
remain bound after SceneBuilder saves and the player loads generated scenes.

Scene controllers call `StoryDirector.LoadScene("S0"|"S1"|"S2", head, wrist)`.
`DialogueDatabase.Load` reads the selected language's scene and uses the other language for
missing line/hint IDs, warning when fallback is used. `Parse`, `WithFallback`, queues and
sequence state remain Unity independent. English and Korean sources keep the same IDs,
mode, icon and speaker color. Narration deliberately retains an empty name tag.

Language changes replace both current and future dialogue text without reopening/closing
the sequence or firing completion. Fully revealed lines stay revealed; partly revealed lines
keep their character count. Bark queues retain canonical `left`/`right` tokens until rendering,
so visible and queued warnings translate correctly without changing direction or resetting
their timers/once-memory. Hint completion/fade state and quest progress are retained.
`Subtitle.ShowKey` binds timed subtitles without restarting their timeout. Results retain
their displayed run and basket award while reformatting the labels. Desktop help/HUD use
the same tables; the Galilee info card lives with the localized hint data.

All world-space canvases now use a CanvasScaler with `dynamicPixelsPerUnit = 2`.
Story panels use 0.0018 world units per layout unit, 56-point body text, 44-point hints and 48-point
speaker text; advance/key labels are 40 points. Best-fit is disabled throughout,
and line spacing is 1.08. Task 15 replaces the oversized fixed rectangles with the
content-fitting layout described below.
The wrist view uses 48-point text and a larger layout at a 0.00045 scale; the desktop quest
view keeps its existing screen-space sizing. Title, result and subtitle layouts also use
larger text and the original Noto Sans KR font. The title subtitle sits below the menu.

`SceneSnapshot.Run` explicitly captures `S0_dialogue.png`, `S1_dialogue.png`, `S2_hint.png`
in English, plus `S0_dialogue_ko.png`, and restores the original language without writing
PlayerPrefs. `VerifyStoryText` logs `SNAPSHOT_TEXT` with the actual Noto H-glyph cap height
projected into a 1280×720 camera, atlas density, preferred height and available height.
It rejects cap heights below 16 px for dialogue/body, 14 px for speakers, 15 px for hints,
as well as vertical clipping or best-fit shrinking.

`DialogueScriptSyncTests` checks all 80 line/hint IDs in each language against the two
approved scripts, the script's UI translation table, and all 50 nonempty string-table keys
and format placeholders. `LocalizationTests` covers immediate visible label/subtitle/result
updates, dialogue callbacks, hints, quest progress, queued side warnings, and every translated
line/hint fitting its fixed text area. The pure model suite covers fallback warnings and
sequence relocalization. Unity rendering, EditMode/PlayMode execution and actual PNG capture
remain orchestrator checks; source checks do not establish visual success.

## Compact story layout (Tasks 15 and 17)

All sizes below are canvas layout units; height is measured from content, including padding.
The original fonts, palette, 2.0 atlas density, 0.0018 scale and lazy yaw follow are retained.

| View | Layout | Placement | Approximate maximum projection at 1280x720 / 60-degree vertical FOV |
| --- | --- | --- | --- |
| Hint Card | 1100 wide; instruction wraps at 956, up to three lines, with a separate desktop-key row | Bottom edge +14 degrees, 2.15 m away; grows upward | At most 640 x 200 px |
| Bark | Fits name and one text line side by side; at most 1100 wide, about 114 high | Top edge -18 degrees, 2.1 m away; grows downward | 639 x 70 px |
| Dialogue | 1280 wide, about 184-351 high; body wraps at 1000 | Centre -20 degrees, 2.4 m away | At most 760 x 200 px, with at least 24 px viewport margin |

Dialogue reserves each complete page's measured height during typewriting. The 64-unit-high
advance label occupies a separate column beside the last body line, below the speaker row.
Ordinary dialogue prefers two-line pages; narration and Scripture references use three.
Page breaks follow sentence/clause punctuation; Korean `고 `/`며 ` endings are a fallback.
A long spoken clause may use the third line to avoid cutting a phrase. A terminal Scripture
reference stays with its preceding clause. Advance first finishes the current typewriter page,
then moves to the next page, and only the final page advances the canonical line/sequence.
Line IDs, opened/closed events and completion callbacks remain unchanged. Relocalization
keeps the current page/reveal state, clamping the page index if the new translation is shorter.

Long barks use one-line pages, with each page visible for `BarkQueueState.Duration(page)`.
Dialogue hides and pauses them as before. Each bark page is measured independently at its
final width, rather than using line-start offsets from the original paragraph. Multi-page
barks retain that measured width, fixing the S0_31 English rewrap/clipping regression.
Hints never page: the entire instruction is visible in 44-point text, with desktop keys below.
Localization retains bark page/timer, once-memory, and hint completion/fade state. Text is
measured by uGUI's TextGenerator at the real font and density, including while hidden;
no string-table edits, font replacement, palette changes or best-fit shrinking are used.

`VerifyStoryText` also checks actual projected panel corners: hint <=640x200 px with bottom
>=+14 degrees, bark <=700x90 px with top <=-18 degrees, dialogue <=760x200 px with centre
at -20 degrees, with a >=24 px margin on all four sides, and all three entirely inside
the straight-ahead viewport. The advance indicator is also checked inside its panel. Every
visible story panel (including wrist/desktop quests) must leave an active Jesus light target's
viewport point outside its rect. Existing cap-height and text clipping assertions remain.
Story snapshots now also include S1 light dialogue, S1 light hint plus bark, and Korean S2.

LocalizationTests measures every English/Korean page, verifies label bounds, and reconstructs
the source text to detect missing content. `EveryHintFitsOneCardWithoutPaging` checks all
44 localized hints in both VR and desktop modes, including three-line limits, exact text,
key-label bounds, cap height, and unchanged text after a long timer tick.
StoryPaginationTests covers punctuation, Korean fallback, three-line selection, references,
long spoken clauses and independent bark measurements. SceneBuilderTests exercises actual S1/S2 light
views in both languages, plus an intentionally overlapping panel to prove the assertion fails.
StoryModelTests covers paging, callback order, typewriting and relocalization independently
of Unity. Task 17 source-check artifacts, the standalone model runner and supplemental GDI
font-metric checks of all 132 localized lines and 44 hints are in `Temp/Task17SourceCheck`.
Rendering and full EditMode/PlayMode execution remain orchestrator checks.

## S1 rowing and audio

S1 is a rowing-only mission. Swing both tracked controllers fore/aft in the rig's tracking
space, or hold R in desktop mode, including release players. A 0.4-second time-weighted
mean absolute Z speed maps 0.2–1.4 m/s to hand power; one hand contributes up to 70%,
both up to 100%. Visual oars and disciples share the same power-driven stroke phase.
The oar_stroke sound is limited to one per 0.7 seconds. T1 switches its full instruction
between VR and desktop; reaching 10% completes it. S1_10/11/12 still fire at 25/50/75%.
S1_13 warns after six unpaused seconds below 0.5 m/s after the opening ends.
Rowing completion or 120 unpaused seconds starts the existing light reveal. Arrival,
T3, ray/trigger or desktop L/click selection, S1_37 and the S2 transition remain unchanged.

Dialogue page advances, promoted hints and completed quests use GameAudio's 2D UI cues.
No cue repeats merely because text is repaginated or relocalized. Gameplay tuning,
source-check results and the changed-file list are in `.orchestra/task16-report.md`.

Layout references reviewed: the installed uGUI `UIBasicLayout.md`, `HOWTO-UIFitContentSize.md`
and `script-CanvasScaler.md`. No package or scene-asset changes are required.
