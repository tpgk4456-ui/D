# Task 02 — Scene 2 obstacles + spawner (Eyes on the Light)

Builds on Task 01 (Assets/_Project/Scripts/Core: WindUpGauge, WindUpModel, BodyPoseDetector, ArmSwingLocomotion, SinkRescueController, HeadHitbox, IObstacle). Read those files first and reuse them; do not rewrite them unless a bug blocks you (report any change).
Design doc: ../Eyes_on_the_Light_proposal_source.html, section "장애물 5종" and "구간 구성".
Scripts + tests only. No scenes. Prefab-free: obstacles must be creatable from code (primitives) so a later scene-builder task can instantiate them.

## Folder
- `Assets/_Project/Scripts/Obstacles/` in the same runtime assembly (EyesOnTheLight.Runtime), namespace `EyesOnTheLight.Obstacles`.
- Tests in the existing EditMode test assembly.

## Shared
- `ObstacleBase : MonoBehaviour, IObstacle` with: references to WindUpGauge / BodyPoseDetector / player root (injected by spawner via `Init(PlayerContext ctx)`), a telegraph phase (duration configurable) then active phase, `OnHeadHit` that applies penalty through gauge.Hit (gauge already handles 1s invulnerability) and fires a static event `ObstacleEvents.Hit(type)` / `ObstacleEvents.Dodged(type)` used later for result stats.
- `PlayerContext` (plain class): head, leftHand, rightHand, originRoot, gauge, pose, sink controller, lightTarget.
- Telegraph: optional AudioSource 3D (spatialBlend 1) played at telegraph start; visual cue object.
- Put each obstacle's pass/fail decision in a pure static method so it can be unit tested.

## Obstacles (numbers from design)
| Type | Spawn | Telegraph | Dodge rule | Hit penalty |
|---|---|---|---|---|
| FloatingDebris | static, on the straight path between player and light | none | solid collider (non-trigger, on a layer the player CharacterController collides with) — player must walk around | blocks movement only, no spring loss |
| FlyingDebris | 60–120° to the side-front at head height, flies toward head at ~4 m/s | wind sound 1.5 s | hand collider (sphere trigger on each hand, created by spawner) touching it while hand speed >= 1.5 m/s → deflect: add Rigidbody force away, counts as Dodged | spring −0.25 + camera shake event |
| SideWave | from left or right, sweeps across player position | spray + roar 2 s | at impact time, head must be leaning to the OPPOSITE side of the wave origin (|LeanX| > 0.25 toward away side) | spring −0.30 and push origin back 1 m (horizontal, away from light) |
| Lightning | marks a glowing ring (radius 1.2 m) on the water at the player's current horizontal position | ring visible 1.5 s; also RegisterThreat on FearLookDetector at strike point during telegraph+strike | at strike moment, player horizontal distance from ring centre > ring radius | spring −0.40 |
| WaveWall | front, between player and light, blocks view of light (tall quad/box that hides lightTarget visually) | roar, approaches over 3 s | while wall passes player (1.5 s window), IsDucking must be true for the whole window | spring set to 0 (Hit(1f)) → sink/rescue flow |

Dodged event fires when an obstacle completes without hitting.

## Spawner / data
- `ObstaclePattern : ScriptableObject`: list of entries {time (s from section start), type, side (Left/Right/Front/Auto), params}.
- `StageSection : ScriptableObject`: name, duration, pattern.
- `ObstacleSpawner : MonoBehaviour`: plays a list of StageSections in order (or is driven by distance progress — use time for now), spawns obstacles relative to player/light, cleans them up. Exposes CurrentSection, OnSectionChanged, OnAllSectionsFinished.
- `DefaultStageFactory` (static, runtime): builds the 5 default sections from the design in code (Practice 0:00–0:40, DebrisField 0:40–1:50, Storm 1:50–3:00, WaveWall 3:00–3:40, Arrival 3:40–4:00) with sensible obstacle timings so a scene builder can use them without assets. Practice: 1 floating debris. DebrisField: floating debris field + flying debris every ~6 s. Storm: side waves + lightning alternating every ~5 s. WaveWall: 2 wave walls. Arrival: none.
- `ObstacleFactory` static: creates each obstacle GameObject from primitives with placeholder URP Lit materials (use `new Material(Shader.Find("Universal Render Pipeline/Lit"))`, fallback to Standard if null), correct colliders, and component.

## Stats
- `RunStats` (plain class, singleton-ish static instance reset per run): time, rescues (subscribe to SinkRescueController.OnRescued), hits per type, dodges per type, star rating method: 3 stars if time <= 300 s and rescues == 0, 2 stars if rescues <= 2, else 1.

## Tests (EditMode)
Pure-rule tests for: SideWave dodge (lean side), Lightning outside ring, WaveWall duck for whole window (fails if stand up mid-window), FlyingDebris deflect speed threshold, DefaultStageFactory produces 5 sections with total 240 s and expected obstacle types per section, RunStats star rating.

## Done when
Same Unity EditMode command as Task 01 passes with 0 failures and no `error CS`:
`"C:/Program Files/Unity/Hub/Editor/6000.6.2f1/Editor/Unity.exe" -batchmode -nographics -projectPath "C:/Users/USER/orchestra-test/vr_project/EyesOnTheLight" -runTests -testPlatform EditMode -testResults "C:/Users/USER/orchestra-test/vr_project/EyesOnTheLight/TestResults-EditMode.xml" -logFile "C:/Users/USER/orchestra-test/vr_project/EyesOnTheLight/.orchestra/unity-test.log"`
End with a short summary: files, tests count/pass, deviations.

## Sandbox note
Unity cannot run inside your sandbox (no license). Do not keep retrying the Unity command. Write code carefully so it compiles; the orchestrator (Claude) runs Unity outside the sandbox and will send back any compile errors or test failures. In EditMode tests never use SendMessage to call Unity messages; call public methods instead.
