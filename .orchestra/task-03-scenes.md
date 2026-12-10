# Task 03 — Scene 1 mechanics, scene flow, Scene 0/3 logic (Eyes on the Light)

Builds on Task 01/02 code in Assets/_Project/Scripts. Read it first; reuse, don't rewrite.
Design doc: ../Eyes_on_the_Light_proposal_source.html (Scene 0, Scene 1, Scene 3, 전환 table).
Scripts + tests only. Scene assembly is the next task, so everything must be wireable from code (public Init/Configure methods, no reliance on inspector-only setup).

## Folder
`Assets/_Project/Scripts/Flow/` and `Assets/_Project/Scripts/Boat/` and `Assets/_Project/Scripts/Ending/` in EyesOnTheLight.Runtime. Namespaces EyesOnTheLight.Flow / .Boat / .Ending.

## Scene flow
- Scene names (constants in `SceneNames`): `S0_Lakeshore`, `S1_Boat`, `S2_WalkOnWater`, `S3_ReachJesus`.
- `SceneFlow` MonoBehaviour, DontDestroyOnLoad singleton: `GoTo(string scene)` → fade to black (0.6 s) via a screen-space-overlay-free approach that works in VR: a small inverted-normal sphere or quad parented to the main camera with an unlit transparent black material, alpha animated) → `SceneManager.LoadSceneAsync` with allowSceneActivation false until fade complete and progress >= 0.9 → activate → fade in. Prevents double transitions. Re-parents the fade object to the new main camera after load.
- `RunStats` (from Task 02) persists across scenes; reset when entering S1.

## Scene 0 — Lakeshore
- `TitleMenu`: world-space Canvas with a "시작" button usable by XRI ray interactor (needs `TrackedDeviceGraphicRaycaster`) and also by keyboard Enter for editor debug. On press → SceneFlow.GoTo(S1). Narration hook: optional AudioSource played on start; subtitle text "오병이어 이후, 예수님은 제자들을 배에 태워 먼저 보내셨다 (마 14:22)".

## Scene 1 — Boat in the storm
- `BoatRocker`: rocks the boat transform (small roll/pitch sine, amplitude configurable, default roll 3°, pitch 2°) — keep small for comfort.
- `Oar`: uses `XRGrabInteractable`. While grabbed, project the grabbing hand's velocity onto the boat's backward axis; positive pull adds to `BoatProgress` (plain-class model `RowingModel`: progress 0..1, headwind constantly reduces it at 0.02/s, each pull adds pullSpeed * dt * 0.05, clamp). Keyboard debug: R key adds rowing.
- `SwingingBoom`: boom (moving part) swings across at head height every 8–12 s with 1.5 s warning (creak sound + slight wobble). If head (HeadHitbox) is hit while not ducking → push the boat progress back by 0.1 and camera shake event. Use BodyPoseDetector.IsDucking.
- `DiscipleRower`: placeholder NPC whose two arm transforms rotate in a rowing cycle (moving parts) — procedural, no Mixamo dependency.
- `StormEvents`: when RowingModel progress reaches 1 OR 90 s elapsed (whichever first), spawn/approach the light from the horizon, subtitle "유령이다!", then enable "point at the light and pull trigger" — detect with XRI ray hovering the light collider + activate/select, or keyboard L for debug → subtitle "오라" → SceneFlow.GoTo(S2).

## Scene 2 — glue only
- `WalkOnWaterDirector`: holds PlayerContext, starts ObstacleSpawner with DefaultStageFactory sections, ends when player is within 1.5 m of lightTarget (horizontal) AND spawner finished arrival or simply on reach → RunStats stop timer → SceneFlow.GoTo(S3). Light target moves slowly away? No — static light at configurable distance (default 60 m).

## Scene 3 — Reach Jesus
- `EndingSequence`: wind stops (calls a `WeatherController.SetCalm()` hook if present), subtitle "믿음이 작은 자여, 왜 의심하였느냐 (마 14:31)", then shows `ResultPanel` world-space canvas: time mm:ss, rescues, dodged count, hits count, stars (★☆☆ text). Buttons: "다시 하기" → S1, "처음으로" → S0.

## Shared helpers
- `Subtitle` world-space text that follows the camera at 2 m, lazy-follow (slerp), used by all scenes.
- `WeatherController`: drives rain particle emission, ambient wind audio volume, and a directional light intensity; SetStorm()/SetCalm().

## Tests (EditMode)
RowingModel (headwind decay, pull adds, clamp, debug), SceneNames constants valid, ResultPanel formatting function (pure: FormatTime(185) == "3:05", stars string), SceneFlow guard against double transition (pure state helper).

## Done when
Same Unity EditMode test command as Task 01 passes, 0 failures, no `error CS`.
`"C:/Program Files/Unity/Hub/Editor/6000.6.2f1/Editor/Unity.exe" -batchmode -nographics -projectPath "C:/Users/USER/orchestra-test/vr_project/EyesOnTheLight" -runTests -testPlatform EditMode -testResults "C:/Users/USER/orchestra-test/vr_project/EyesOnTheLight/TestResults-EditMode.xml" -logFile "C:/Users/USER/orchestra-test/vr_project/EyesOnTheLight/.orchestra/unity-test.log"`
End with a short summary.

## Sandbox note
Unity cannot run inside your sandbox (no license). Do not keep retrying the Unity command. Write code carefully so it compiles; the orchestrator (Claude) runs Unity outside the sandbox and will send back any compile errors or test failures. In EditMode tests never use SendMessage to call Unity messages; call public methods instead.
