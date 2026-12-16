# 유니티에서 장면 편집하기

1. **Unity Hub**를 열고 **Add → Add project from disk**를 누르세요. 이 `VR_project` 폴더를 고른 뒤 **Unity 6000.6.2f1**로 여세요.
2. 위쪽 **Eyes on the Light → 장면 열기**에서 원하는 장면을 고르세요. **S0**는 호숫가와 타이틀, **S1**은 폭풍 속 배, **S2**는 물 위 걷기, **S3**는 예수님에게 도착하는 장면이에요.
3. 왼쪽 Hierarchy에서 물건을 고르고, 오른쪽 Inspector에서 위치·크기·색 등을 바꾸세요. **장면은 Ctrl+S로 저장하세요.** 테스트나 빌드를 해도 저장한 장면을 코드로 다시 만들지 않아요.

## PC에서 해 보기

**Eyes on the Light → PC에서 VR 헤드셋 사용 (Quest Link)**의 체크를 끄고 ▶ Play를 누르세요. Play는 항상 S0 타이틀에서 시작해요. Game 창을 클릭하고 시작 버튼을 누르세요.

- 마우스: 둘러보기, 클릭: 배 타기·빛 선택·다가온 물건 쳐내기. Esc: 마우스 풀기.
- S0: WASD로 걷기, E로 물건 집기·내려놓기·배에 싣기. 매듭을 잡고 S로 당기기.
- S1: 원이 겹칠 때 R을 눌러 노 젓기. L 또는 클릭으로 다가온 빛 선택.
- S2: R로 (빛을 바라보면서도 가능) 팔 흔들어 걷기, Ctrl로 숙이기, Q/E로 좌우 기울이기.
- Enter: 대화 넘기기, F1: 도움말, F10: 한국어/영어. 에디터에서는 F5/F6/F7/F8로 S0/S1/S2/S3 이동.

## 헤드셋으로 해 보기

**Quest에 앱 설치**

Meta 개발자 계정을 준비하고, 휴대폰의 **Meta Horizon 앱**에서 헤드셋의 **개발자 모드**를 켜세요. Quest와 PC를 USB-C 케이블로 연결하고, 헤드셋을 쓴 뒤 **USB 디버깅 허용**을 누르세요. Unity에서 **Eyes on the Light → 7. Quest에 설치하고 실행**을 누르세요. 설치된 앱은 Quest 라이브러리의 **알 수 없는 출처(Unknown sources)**에서 찾을 수 있어요.

**PC 연결 (Quest Link)**

PC에 **Meta Horizon Link 앱**을 설치하고, 앱 설정에서 **OpenXR 런타임을 Meta로 지정**하세요. Quest를 PC에 연결하고 헤드셋에서 **Quest Link**를 켜세요. Unity에서 **Eyes on the Light → PC에서 VR 헤드셋 사용 (Quest Link)**의 체크를 켠 뒤 ▶ Play를 누르세요. PC로 돌아오려면 Play를 끄고 메뉴 체크도 끄세요.

컨트롤러로 버튼을 가리켜 선택하고 물건을 잡으세요. S0에서는 매듭이나 밧줄을 그립으로 잡고 몸 쪽으로 힘껏 세 번 당기세요. 잡은 채 손을 12cm 이상 되돌렸다가 다시 12cm 이상 당기거나, 그립을 놓고 다시 잡으면 다음 당김을 할 수 있어요. 팔을 흔들어 노를 젓거나 걷고, 몸을 숙이거나 기울여 장애물을 피하세요.

## 함께 바뀌는 물건: 프리팹

Project 창에서 아래 폴더의 프리팹을 **두 번 클릭**하면 편집할 수 있어요. 프리팹 편집 화면에서 저장하면 연결된 장면에도 반영돼요. 한 장면의 위치만 바꾸려면 그 장면에서 편집하세요.

| 바꾸려는 것 | 열 곳 |
|---|---|
| S0 산·땅·나무 | `Assets/_Project/Art/Backgrounds/S0_Background.prefab` 또는 **Eyes on the Light → S0 배경 편집 (프리팹 열기)** |
| S1·S2·S3 바다·조명·장식 | `Assets/_Project/Prefabs/S1`, `S2`, `S3` 안의 `S1_Environment`, `S2_Environment`, `S3_Environment` |
| S3 섬·나무 | `Assets/_Project/Prefabs/S3/S3_Background.prefab` |
| 각 장면의 배·제자·예수님·빛 기둥 | `Assets/_Project/Prefabs/S0`~`S3` 안의 `Boat`, `Disciple…`, `Jesus…`, `LightPillar` |
| 타이틀·안내·게이지 | 같은 장면 폴더의 `UI_…` 프리팹 |
| S2 장애물 모양·단계별 설정 | `Assets/_Project/Resources/ObstacleArt.asset`, `Assets/_Project/Generated/`의 단계 설정 에셋 |

하늘은 **Window → Rendering → Lighting → Environment → Skybox Material**에서 바꿔요. 원본을 바꾸고 싶다면 먼저 `Assets/_Project/` 안에 복사해서 연결하세요.

`Assets/_Project/Generated/` 안의 파일도 지금 장면이 쓰는 소중한 파일이에요. 지우지 마세요. **`Assets/Idyllic Fantasy Nature/`와 `Packages/`는 건드리지 마세요.** 조명·바다·캐릭터를 바꿀 때는 위 프리팹이나 Inspector에서 연결된 프로젝트 에셋을 편집하세요.

## S1/S2 storm look (task 08c)

Save scene edits, then run **Eyes on the Light > Migrations > 08c Storm Look** (`EyesOnTheLight.EditorTools.Migration08c.Run`). It patches saved S1/S2 scenes and both renderer assets, preserves mesh GUIDs and existing prefab hand edits, and logs `MIGRATION_08c_COMPLETE`. Run it after the other 08 migrations.

The main camera's `StormLens` has the master switch, rain/rush strengths and desktop FOV kick. Defaults: rain 0.72, rush 0.8, Perfect/Good pulse 1.0/0.62, attack/release 0.1/0.6 s, speed sustain 0.12, desktop FOV +12 degrees at Perfect peak; XR uses half rain, 35% rush and no FOV kick. S0/S3/title and zero strengths enqueue no lens pass. The sea spectrum/height API and hull clipping stay unchanged.

Rain follows the player in a 22 m box: 1,200 drop slots + 220 splash slots (1,420 total), 1,500 drops/s, lifetime 0.75 s, velocity (-5.5,-23,-2.5) m/s. Water palette: deep (0.008,0.023,0.035), crest (0.025,0.082,0.095), foam (0.65,0.73,0.74). Fog density 0.009, sun intensity 0.18. Blender waves: 4,480 triangles each, 4 m / 12 m length, original -Z curl/pivot, 1.4 m duck clearance and 0.8 m judged slab. Submerged skirts are intentional.

Blender source: `.orchestra/build_08c_waves.py` and `.orchestra/08c-StormWaves.blend`. Mesh data in `Assets/_Project/Generated/Storm08c/*.json` is copied into the existing Mesh assets by the migration. Material/random/wire reviews are `.orchestra/08c-wave-*.png`; body and individual airborne spray QA passes, with the submerged skirt as the only body warning. Wireframe overlay has exaggerated miters on the thin submerged end caps; the numerical mesh checks confirm no degenerate faces, open edges or crossings. Run `node .orchestra/validate_08c.cjs` for offline topology, footprint, pinned clearance, unchanged height source and licence checks.

After migration, run EditMode tests (StormLook08cTests, StormSeaTests, StormWaveTests and related scene tests), then `SceneSnapshot.Run`. New captures: `S1_stroke-peak.png` and `S2_storm-hazards.png`. Runtime, editor and EditMode test assemblies compile offline against the installed Unity 6000.6.2f1/URP assemblies. Unity was not launched for task 08c. GPU shader compilation, render graph/MSAA/multiview rendering and final PC/Quest brightness require the conductor's Unity/device checks.

## Task 08b: boat stems, synchronized rowing and distant S1 reveal

Save open scene edits, then run `EyesOnTheLight.EditorTools.Migration08b.Run` (menu: **Tools > Eyes on the Light > Migrations > 08b Boat and S1**). It edits only the two S1 rower prefabs, S1 light/HUD prefabs, and the saved S1 scene; it never rebuilds scenes. Repeating it does not duplicate components or the pillar. It refuses to discard unsaved scene edits.

Each boat's existing `Hull` mesh now contains solid bow/stern posts: 24 added triangles, 1,836 total for Boat_Calm and 1,740 for Boat_Storm. Original FBX vertices, triangles, node/geometry names, object IDs, transforms, colour layer, and importer files are preserved. The S1 hull water mask is unchanged. The existing Arms meshes already include both hands and their oars, so no disciple FBX or duplicate oar is needed.

Judgments start both disciples and the player's oars on the shared rhythm clock. Each stroke lasts 0.8 s: catch 0.16 s, drive through 0.50 s, recover through 0.80 s. Perfect: torso +18/-12 degrees, arm pull -10/+24 degrees; Good 75%, off-beat 30%; idle up to 0.5 degrees. Restarts retain the rendered pose. Perfect text is bright blue (0.15,0.70,1), Good yellow (1,0.90,0.05), with a dark outline.

S1 Jesus now stops 60 m from the current boat, including its final coast (supersedes earlier 28 m notes). The start remains 120 m, fade 7 s, approach 14 s; the figure is 1.6x, the restored unfogged pillar is 1.5 x 18 m, and selection radius is 7.5 m. Existing 100 m controller rays and 1,200 m camera far clip are retained. Storm fog stays authored; the reveal figure and pillar use existing unfogged shaders.

After migration, run Boat08bTests, RowingStrokePoseTests, BoatComponentTests, BoatMissionModelTests, RhythmRingHudTests, SceneBuilderTests, HullWaterMaskRenderTests and StormBoatPlayTests. `SceneSnapshot.Boat08bViews(dir)` (also called by `SceneSnapshot.Run`) captures catch, drive, recovery, blue/yellow feedback and the 60 m arrival from the saved seated camera. No Unity process or CLI was launched for 08b; final scene, imported fileID, GPU water-mask and PC/Quest visual checks belong to the conductor.

Offline evidence: `.orchestra/08b-boat-stems.py`, `08b-boat-qa.json`, `08b-bow-*.png`, `08b-model-tests.log` and `08b-compile-full.log`. Both boats pass vertex-colour game QA and 32 rays each; all before/after exterior/interior/above and random/wire sheets were inspected. Accepted unchanged warnings: 18 seam duplicates, 24 hidden back-to-back face pairs, and the authored keel at -0.57 m (pivot retained). UVs are intentionally absent on these untextured vertex-colour meshes. 49 pure C# tests pass. The complete runtime, editor, EditMode/PlayMode test assemblies and player runtime compile offline against the installed Unity assemblies.

## S2 dodgeable hazards (task 08a)

Save S2 hand edits, then run **Eyes on the Light > Migrations > 08a Dodgeable Hazards** (`EyesOnTheLight.EditorTools.Migration08a.Run`). This patches only S2 arm speed/smoothing, removes `Decor Plank` from the S2 environment prefab and scene, updates the five existing stage assets, and adds the ground marker shader to the always-included shaders. It is safe to repeat and logs `MIGRATION_08a_COMPLETE`. Run 08c after the other migrations. No scene or prefab was regenerated.

Tuning: desktop R 4.2 m/s, VR maximum 4.5 m/s, walkScale 2.8 and smoothing 12 (95% ramp in 0.25 s). Waves/lightning predict 1.3 s of current forward travel once; the side lane stays at least 3.2 m ahead. White lane 24 x 4 m, sweep 1.8 s; lightning radius 2.2 m; warning 2.5 s; wall passage 3 s at 2 m/s. Only the route endpoint and 4 m beyond a live required hazard's far edge cap forward travel. Recovery gap is 0.8 s and sinking/rescuing blocks new warnings.

The 110 m route uses Practice 0-.08 (one barrel), DebrisField .08-.20 (two barrels), Storm .20-.75 (left wave, lightning, right wave, lightning), WaveWall .75-.92 (one wall), Arrival .92-1. Triggers are 0, 9, 16, 26, 41, 56, 71, 85 m; the three tutorial barrels occupy the first 22 m, then storm triggers are 15 m apart. They use distance, not elapsed time, and required completion uses the four scheduled types. Barrels spawn 3 m ahead; no flying planks are scheduled.

`GroundHazardMarker` samples the moving sea every frame with at most 490 vertices and one unlit draw per active marker. `HazardWarning` uses the existing Korean-capable world-space uGUI, a white outlined line and shrinking bar at about 2 m, below the faith HUD and above subtitles, with lazy heading follow. The existing peripheral arrow remains. Lightning has outer/inner rings, expanding fill, rotating ticks and a 0.2 s strike flash.

Offline checks: all five C# compilation targets pass; 43 actual pure NUnit cases pass, including 0.7 s reaction/continue/stop escapes; eight desktop/XR-instancing shader variants compile through DXC/D3D without Unity; `node .orchestra/validate_08a.cjs` validates saved stages and localized text. Run ArmSwingModelTests, DefaultStageFactoryTests, ObstacleSpawnerTests, ObstacleComponentTests, DodgeableHazardGeometryTests, DodgeableHazardsTests, DialogueScriptSyncTests, relevant scene tests and WalkingProgressPlayTests after the migration. Unity EditMode/PlayMode execution, migration idempotence in the Editor, PC/Quest rendering, legibility and final sea brightness remain conductor checks.


## Headset walking and rowing (09b sections 5–7)

S0: swing both controllers up/down to walk where you look; right stick turns, left stick teleports. A held prop permits stronger one-hand walking; holding the knot stops walking. S1: swing forward/back or up/down once per beat to row. S2: swing both arms up/down under the existing focus and spring rules. Lost tracking and samples above 6 m/s do not drive headset movement. Desktop controls are unchanged.

양손 컨트롤러를 위아래로 흔들면 바라보는 쪽으로 걸어요. 오른쪽 스틱으로 방향을 돌리고, 왼쪽 스틱으로 순간이동할 수 있어요. / 양손 컨트롤러를 앞뒤나 위아래로 흔들어 노를 저으세요. / 이제 양팔을 위아래로 흔들어 걸어요. 빛을 바라보면서 걸어도 돼요. 고개가 향한 쪽으로 걸어가요
