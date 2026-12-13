# BLACKOUT 상호작용 흐름

[이슈 #5 · 오브젝트 상호작용 시스템](https://github.com/HyeYeonLee0112/Blackout/issues/5) · CargoStation 씬

플레이어가 대상을 바라보면 조준점 아래에 가능한 행동이 뜬다. E키를 길게 누르는 작업이라면 조준점 주변의 원이 채워진다. **PlayerInteraction이 진행률을 계산하고, InteractionPresenter가 표시할 내용을 고르고, InteractionView가 화면에 그린다.**

> 아래의 1.5초 수색은 임시 대상으로 검증한 예시다. 실제 컨테이너의 랜덤 보상 추첨과 인벤토리 지급은 후속 작업이다.

## 1. Unity에서 어디에 연결돼 있나

```text
CargoStation
├── Player
│   ├── Player                 입력과 이동 처리
│   └── PlayerInteraction      대상 선택과 진행 상태 관리
└── HudCanvas
    └── Interaction
        ├── InteractionPresenter
        │   ├── Interaction   → 씬의 PlayerInteraction 참조
        │   └── View          → InteractionView의 화면 요소 참조
        └── InteractionPrompt
            ├── HoldGauge
            │   └── Fill      원형 게이지
            ├── PromptRow     E키, 전력 아이콘, 행동 문구
            └── HoldHint      길게 누르기 안내
```

`InteractionPresenter`는 [HudCanvas 프리팹의 Interaction 오브젝트](../../Assets/BLACKOUT/Prefabs/UI/HudCanvas.prefab#L1628)에 붙어 있다. `InteractionView`는 Presenter가 보관하는 일반 C# 클래스다. Inspector에서 **Interaction Presenter → View**를 펼치면 각 화면 요소의 연결을 볼 수 있다. 플레이어 참조는 [CargoStation 씬](../../Assets/BLACKOUT/Scenes/CargoStation.unity#L47078)에 저장된다.

## 2. 대상 탐색부터 화면 표시까지

```mermaid
flowchart TD
    subgraph Input["입력 · Player"]
        A["Player.Update()<br/>조작 가능 여부 확인"]
        B["시점 회전과 이동 반영"]
    end
    subgraph Logic["선택과 실행 · PlayerInteraction"]
        C["RefreshTarget()<br/>카메라 정면 2m 탐색"]
        D["HandleInput()<br/>E키 누름과 유지 시간 처리"]
        E["ResetInteraction()<br/>선택과 진행도 초기화"]
        F["현재 대상과 진행 상태"]
    end
    subgraph Screen["화면 갱신 · HUD"]
        G["InteractionPresenter.LateUpdate()"]
        H["InteractionView<br/>안내와 게이지 갱신"]
    end
    A -->|조작 가능| B
    B --> C
    C -->|선택 갱신 후| D
    A -->|일시정지 또는 입력 차단| E
    D --> F
    E --> F
    F -->|같은 프레임에 상태 조회| G
    G -->|표시 함수 호출| H
```

[Player.Update()](../../Assets/BLACKOUT/Scripts/Players/Player.cs#L56)는 이동을 반영한 뒤 [RefreshTarget()](../../Assets/BLACKOUT/Scripts/Interactions/PlayerInteraction.cs#L34)과 [HandleInput()](../../Assets/BLACKOUT/Scripts/Interactions/PlayerInteraction.cs#L62)을 순서대로 호출한다.

- 카메라 정면에서 가장 먼저 부딪힌 물체와 그 부모에서 `IInteractable`을 찾는다. 트리거는 무시한다. 벽이 먼저 맞으면 뒤의 대상은 선택되지 않는다.
- [IInteractable.GetInteractionInfo()](../../Assets/BLACKOUT/Scripts/Interactions/IInteractable.cs)로 [행동 이름, 소요 시간, 차단 사유](../../Assets/BLACKOUT/Scripts/Interactions/InteractionInfo.cs)를 읽는다. 조회만으로는 행동이 실행되지 않는다.
- Unity가 `Update()` 이후에 `LateUpdate()`를 호출한다. Presenter는 이 시점에 최신 상태를 읽는다. 플레이어가 화면을 직접 갱신할 필요가 없다.

## 3. Presenter는 어떤 안내를 선택하나

```mermaid
flowchart TD
    subgraph P["InteractionPresenter.LateUpdate() · 표시 판단"]
        A["PlayerInteraction.GetCurrentInfo()"] --> B{"행동 이름이 있나?"}
        B -->|예| C{"실행할 수 있나?"}
        C -->|예| D{"길게 누르는 중인가?"}
    end
    subgraph V["InteractionView · 화면 표시"]
        E["Hide()<br/>안내 전체 숨김"]
        F["ShowBlocked()<br/>차단 사유 표시"]
        G["ShowProgress()<br/>청록색 원과 진행 문구"]
        H["ShowPrompt()<br/>E키와 행동 이름"]
    end
    B -->|아니요| E
    C -->|아니요| F
    D -->|예| G
    D -->|아니요| H
```

| 상황 | 조준점 주변에 보이는 내용 |
|---|---|
| 대상 없음 또는 입력 차단 | 상호작용 안내 없음 |
| 즉시 실행 가능 | E · 획득하기 |
| 길게 누르기 대기 | E · 수색하기와 그 아래 ‘길게 누르기’ |
| 수색 진행 중 | 원형 게이지와 ‘수색 중’ |
| 전력 부족 | 번개 아이콘과 주황색 ‘전력 부족’ 문구. E키는 숨김 |

[Presenter의 판단 순서](../../Assets/BLACKOUT/Scripts/UI/Interaction/InteractionPresenter.cs#L16)에서 차단 여부를 먼저 확인한다. 현재 번개 아이콘은 `BlockedReason`이 정확히 `전력 부족`일 때만 표시한다. 다른 차단 사유는 문구만 표시한다.

## 4. E키를 1.5초간 누르면 어떻게 되나

```mermaid
sequenceDiagram
    actor U as 플레이어
    participant P as Player
    participant I as PlayerInteraction
    participant T as 수색 대상
    participant R as InteractionPresenter
    participant V as InteractionView
    U->>P: E키 누르기
    P->>I: HandleInput(누름, 유지, 현재 시간)
    I->>T: GetInteractionInfo()
    T-->>I: 수색하기, 1.5초, 실행 가능
    I->>I: BeginInteraction에서 시작 시각 기록
    loop 같은 대상을 보며 키를 유지하는 동안
        P->>I: RefreshTarget() 후 HandleInput()
        I->>I: UpdateHold()로 조건 재검사와 진행률 계산
        R->>I: LateUpdate에서 정보와 진행률 조회
        I-->>R: 진행 중 상태와 HoldProgress
        R->>V: ShowProgress(수색 중, 진행률)
    end
    alt 시간이 충족되고 조건 유지
        I->>I: ExecuteInteraction()에서 진행 상태 초기화
        I->>T: TryInteract() 한 번 호출
        T-->>I: 실행 결과 반환
    else 완료 전에 E키를 놓음
        I->>I: CancelHold()로 진행률 초기화
    else 시선 또는 거리 이탈
        I->>I: ClearTarget()으로 선택과 진행률 초기화
    end
    R->>I: 최신 대상 상태 조회
    R->>V: 현재 조건에 따라 안내 갱신 또는 숨김
```

- **즉시 실행**은 소요 시간이 0초다. 키를 누른 순간 실행하므로 위 그림의 대기 과정은 생략한다.
- **취소** 후에도 같은 대상을 바라보면 수색 대기 안내로 돌아간다. 선택 자체가 풀리면 안내가 사라진다.
- **중복 실행 방지**를 위해 이미 처리한 누름은 키를 계속 누르고 있어도 다시 사용하지 않는다. 대상이나 행동이 바뀌면 기존 진행도도 이어받지 않는다.
- **실행 결과**는 대상이 적용한다. 현재 `TryInteract(out _)`는 반환된 실패 문구를 별도로 표시하지 않는다. 화면의 차단 안내는 대상이 제공하는 최신 `BlockedReason`에서 가져온다.

## 5. 원형 게이지가 60% 채워지는 이유

[PlayerInteraction.UpdateHold()](../../Assets/BLACKOUT/Scripts/Interactions/PlayerInteraction.cs#L129)가 누른 시간을 필요한 시간으로 나눈다.

```csharp
double elapsed = currentTime - _holdStartedAt;
HoldProgress = Mathf.Clamp01((float)(elapsed / _heldAction.HoldDuration));
```

[InteractionPresenter.LateUpdate()](../../Assets/BLACKOUT/Scripts/UI/Interaction/InteractionPresenter.cs#L33)가 행동 이름을 진행 문구로 바꿔 진행률과 함께 전달한다.

```csharp
view.ShowProgress(GetProgressLabel(info.ActionName), interaction.HoldProgress);
```

[InteractionView.ShowProgress()](../../Assets/BLACKOUT/Scripts/UI/Interaction/InteractionView.cs#L35)가 원형 이미지에 값을 넣는다.

```csharp
ring.fillAmount = progress;
```

| 누른 시간 | 계산 | 화면 결과 |
|---|---|---|
| 0.375초 | 0.375 ÷ 1.5 = 0.25 | 12시부터 시계 방향으로 ¼ 채움 |
| 0.9초 | 0.9 ÷ 1.5 = 0.6 | 원의 60%를 채움 |
| 1.5초 도달 | 실행 후 진행률 0으로 초기화 | 원을 숨기고 대상의 최신 상태 표시 |

## 검증 범위와 작성 기록

CargoStation 플레이 모드에서 첫 전력 단자에 임시 테스트 대상을 붙여 즉시 실행 안내, 길게 누르기, 원형 게이지 25%·60%, 전력 부족과 완료 후 숨김을 확인했다. 입력값은 테스트 코드로 전달했다. 검증용 컴포넌트는 제거했다.

이슈 #5의 입력 연결, 상호작용 처리와 HUD 연결은 사용자 요청에 따라 Codex가 구현했다. 입력과 실행 처리의 Git 기록은 이혜연 계정의 `7f23e36`, `18cac79`, `eb89aee` 등이다. 이 문서는 현재 작업 폴더의 HUD 연결 코드까지 포함한다.
