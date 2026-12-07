# BLACKOUT

BLACKOUT은 정전된 자동화 화물역을 배경으로 개발 중인 3인칭 액션 게임입니다. 플레이어는 시설 관리 작업자가 되어 제한된 전력을 조명과 승강기에 배분하고 관제탑으로 향합니다. 전력을 넣으면 길이 열리는 동시에 같은 회로의 보안 장치도 깨어납니다.

## 현재 구현

- **화물역 환경** — 컨테이너 통로, 보안 게이트, 화물 승강장, 관제탑을 하나의 씬에 배치했습니다.
- **시설 상태 미리보기** — Unity 에디터에서 보안 문의 개폐와 관제탑의 작업등·냉각 상태를 전환할 수 있습니다.
- **게임 시작** — 시작 씬에서 공통 객체를 준비한 뒤 화물역 씬을 불러오도록 구성했습니다.
- **입력 수집** — Unity Input System으로 이동, 시점, 점프, 조준, 발사, 상호작용 입력을 받는 코드를 작성했습니다.

플레이어 이동과 전투, 전력 수급·배분은 개발 중입니다.

Unity Hub에서 이 저장소의 최상위 폴더를 Unity `6000.3.22f1`로 열고, [BootstrapScene](Assets/BLACKOUT/Scenes/BootstrapScene.unity)에서 Play를 누르면 됩니다.

저장소에는 DanlyVostok의 캐릭터 모델 Striker14가 포함되어 있습니다. 라이선스는 CC BY 4.0입니다. [모델 원본](https://sketchfab.com/3d-models/jumpsuit-low-poly-game-ready-striker14-da288adbddf949aa85962968732f0999)
