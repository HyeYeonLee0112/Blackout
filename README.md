# BLACKOUT

BLACKOUT은 정전된 자동화 화물역을 배경으로 개발 중인 1인칭 액션 게임입니다. 플레이어는 시설 관리 작업자가 되어 제한된 전력을 조명과 승강기에 배분하고 관제탑으로 향합니다. 전력을 넣으면 길이 열리는 동시에 같은 회로의 보안 장치도 깨어납니다.

## 현재 구현

- **화물역 환경** — 컨테이너 통로, 보안 게이트, 화물 승강장, 관제탑을 하나의 씬에 배치했습니다.
- **시설 상태 미리보기** — Unity 에디터에서 보안 문의 개폐와 관제탑의 작업등·냉각 상태를 전환할 수 있습니다.
- **게임 시작** — `CargoStation`에서 직접 시작합니다. 게임 창이 활성화되어 있으면 커서가 자동으로 잠깁니다.
- **플레이어 조작** — `WASD`로 걷고 마우스로 시점을 돌리며 `Space`로 점프합니다.
- **일시정지** — `Esc`로 멈추고 다시 `Esc`를 누르면 이어집니다. 플레이 중 다른 창으로 전환하면 자동으로 멈춥니다. 돌아와 게임 화면을 클릭하거나 `Esc`를 누르면 재개됩니다. 직접 멈춘 게임은 클릭으로 재개되지 않습니다.

전투와 전력 수급·배분은 개발 중입니다.

Unity Hub에서 이 저장소의 최상위 폴더를 Unity `6000.3.22f1`로 열고, [CargoStation](Assets/BLACKOUT/Scenes/CargoStation.unity)을 열어 Play를 누르면 됩니다.

## 스크립트 찾기

[플레이어 코드](Assets/BLACKOUT/Scripts/Players)에서 `Player`가 입력을 읽고 `FirstPersonLook`에 시점 회전을, `PlayerMovement`에 이동과 점프를 요청합니다.

- 새 기능의 첫 스크립트를 작성할 때 `Assets/BLACKOUT/Scripts` 아래에 기능 폴더를 만듭니다. 네임스페이스는 `Blackout.<기능명>`으로 맞춥니다. 예를 들어 `Players/Player.cs`의 전체 클래스 이름은 `Blackout.Players.Player`입니다.
- 파일 정리용 하위 폴더는 같은 기능의 네임스페이스를 유지합니다. 시설 미리보기 코드는 `Blackout.Environment`를 사용합니다.
- 에디터 전용 코드는 `Editor` 폴더 아래에 두고 `Blackout.EditorTools`를 사용합니다. 외부 에셋은 기존 구조를 유지합니다.

## 에셋 출처

저장소에는 DanlyVostok의 캐릭터 모델 Striker14가 포함되어 있습니다. 라이선스는 CC BY 4.0입니다. [모델 원본](https://sketchfab.com/3d-models/jumpsuit-low-poly-game-ready-striker14-da288adbddf949aa85962968732f0999)
