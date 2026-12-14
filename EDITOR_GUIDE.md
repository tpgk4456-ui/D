# 유니티에서 장면 편집하기

1. **Unity Hub**를 열고 **Add → Add project from disk**를 누르세요. 이 `VR_project` 폴더를 고른 뒤 **Unity 6000.6.2f1**로 여세요.
2. 위쪽 **Eyes on the Light → 장면 열기**에서 원하는 장면을 고르세요. **S0**는 호숫가와 타이틀, **S1**은 폭풍 속 배, **S2**는 물 위 걷기, **S3**는 예수님에게 도착하는 장면이에요.
3. 왼쪽 Hierarchy에서 물건을 고르고, 오른쪽 Inspector에서 위치·크기·색 등을 바꾸세요. **장면은 Ctrl+S로 저장하세요.** 테스트나 빌드를 해도 저장한 장면을 코드로 다시 만들지 않아요.

## PC에서 해 보기

**Eyes on the Light → PC에서 VR 헤드셋 사용 (Quest Link)**의 체크를 끄고 ▶ Play를 누르세요. Play는 항상 S0 타이틀에서 시작해요. Game 창을 클릭하고 시작 버튼을 누르세요.

- 마우스: 둘러보기, 클릭: 배 타기·빛 선택·다가온 물건 쳐내기. Esc: 마우스 풀기.
- S0: WASD로 걷기, E로 물건 집기·내려놓기·배에 싣기. 매듭을 잡고 S로 당기기.
- S1: 원이 겹칠 때 R을 눌러 노 젓기. L 또는 클릭으로 다가온 빛 선택.
- S2: 빛에서 눈을 뗀 채 R로 팔 흔들어 걷기, Ctrl로 숙이기, Q/E로 좌우 기울이기.
- Enter: 대화 넘기기, F1: 도움말, F10: 한국어/영어. 에디터에서는 F5/F6/F7/F8로 S0/S1/S2/S3 이동.

## 헤드셋으로 해 보기

Quest Link를 연결하고 위 **PC에서 VR 헤드셋 사용 (Quest Link)**을 켠 뒤 Play를 누르세요. 컨트롤러로 버튼을 가리켜 선택하고 물건을 잡으세요. 팔을 흔들어 노를 젓거나 걷고, 몸을 숙이거나 기울여 장애물을 피하세요. PC로 돌아오려면 Play를 끄고 메뉴 체크도 끄세요.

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
