# BLACKOUT C# 코드 컨벤션

## 코드 작성 규칙 (1~12)

### 1. 과도한 예외 처리를 피한다

실제로 실패할 수 있는 작업에서 오류를 처리한다. 같은 오류를 여러 곳에서 반복해 검사하거나, 모든 함수를 `try/catch`로 감싸거나, 오류를 무시하지 않는다.

예를 들어 Inspector에서 반드시 연결해야 하는 카메라가 빠졌다면 초기화할 때 원인을 알린다. 매 프레임 카메라가 있는지 확인하고 조용히 실행을 건너뛰면 설정 오류를 발견하기 어렵다.

### 2. if 조건에 판단식 3개 이상을 직접 연결하지 않는다

`&&`와 `||`로 연결하는 판단식이 3개 이상이면 의미별로 나눠 `bool` 변수에 담는다. 판단식이 1~2개여도 이름을 붙이면 의도가 더 잘 드러나는 경우에는 변수를 사용한다.

**수정 전**

```csharp
if (gameManager != null && gameManager.IsPlaying && !isMenuOpen)
{
    ReadPlayerInput();
}
```

**수정 후**

```csharp
bool isGameRunning = gameManager != null && gameManager.IsPlaying;
bool canReadInput = isGameRunning && !isMenuOpen;

if (canReadInput)
{
    ReadPlayerInput();
}
```

변수로 분리할 때도 검사 순서를 유지한다. 위 예시에서는 `gameManager`가 있을 때만 `IsPlaying`을 읽는다.

### 3. if 본문이 단순한 return 한 줄이면 중괄호를 생략한다

`return`은 `if` 바로 다음 줄에 한 단계 들여 쓴다. `return false;`처럼 값을 반환하는 경우에도 같은 규칙을 적용한다.

**수정 전**

```csharp
if (gameManager != null && !gameManager.IsPlaying)
{
    return;
}
```

**수정 후**

```csharp
bool isGameStopped = gameManager != null && !gameManager.IsPlaying;
if (isGameStopped)
    return;
```

로그 출력처럼 반환 전에 실행할 문장이 추가되면 중괄호로 묶는다.

```csharp
if (isGameStopped)
{
    Debug.Log("게임 진행이 멈춰 입력을 건너뜁니다");
    return;
}
```

### 4. 불필요한 조건문 중첩을 줄인다

함수에서 더 할 일이 없으면 먼저 반환한다. 이후에 필요한 처리까지 건너뛰지 않도록 주의한다.

예를 들어 이동 입력만 처리하는 함수에서는 다음처럼 쓴다. 착지도 처리하는 함수라면 입력을 막더라도 착지 계산은 계속해야 한다.

```csharp
if (!isPlaying)
    return;

if (!canMove)
    return;

ReadMoveInput();
```

### 5. 이름 표기 방식을 통일한다

클래스·함수·프로퍼티·상수는 `PascalCase`, 일반 private 필드는 `_camelCase`, Inspector 설정 필드·지역 변수·매개변수는 `camelCase`로 쓴다.

| 대상 | 예시 |
|---|---|
| 클래스와 함수 | `PlayerMovement`, `CalculateVerticalDistance()` |
| 프로퍼티와 상수 | `CurrentHealth`, `GroundedVerticalSpeed` |
| 일반 private 필드 | `_verticalSpeed` |
| Inspector 설정 필드 | `moveSpeed` |
| 지역 변수와 매개변수 | `moveInput`, `deltaTime` |

### 6. bool 이름에 참일 때의 의미를 담는다

상태는 `is`, 보유 여부는 `has`, 행동 가능 여부는 `can`, 실행 필요 여부는 `should`를 우선 사용한다.

예를 들어 `check` 대신 `isGrounded`, `hasKey`, `canMove`, `shouldRespawn`처럼 쓴다. 필드와 프로퍼티에도 5번 표기법을 적용해 `_isGrounded`, `CanMove`로 쓴다.

### 7. 수치에 이름을 붙이고 설정과 실행 상태를 분리한다

고정된 계산 기준은 이름 있는 상수로, 개별 객체 설정은 Inspector 필드로 관리한다. 공유 기획값은 `ScriptableObject`에 두고 실행 중에는 읽기 전용으로 사용한다. 플레이 중 바뀌는 값은 해당 기능이 따로 관리한다.

```csharp
private const float GroundedVerticalSpeed = -2f;
[SerializeField, Min(0f)] private float moveSpeed = 4f;
```

여러 캐릭터가 공유하는 최대 체력은 설정 에셋에서 읽고, 현재 체력은 캐릭터마다 따로 보관한다.

### 8. 필요한 범위만 공개한다

Inspector 설정에는 `[SerializeField] private`을 사용한다. 외부에서 값만 읽어야 하면 읽기 전용 프로퍼티를 제공한다.

```csharp
[SerializeField] private float moveSpeed = 4f;
public float MoveSpeed => moveSpeed;
```

### 9. 객체를 연결할 때 반복 탐색과 초기화 순서 의존을 피한다

같은 GameObject의 필수 컴포넌트는 `Awake`에서 `GetComponent`로 한 번 찾아 저장한다. 외부 객체는 Inspector로 연결하거나 일반 C# 클래스의 생성자로 전달한다. `Update`에서 고정된 객체를 반복 탐색하지 않는다. 다른 객체의 `Awake` 호출 순서에 의존하지 않는다.

```csharp
[SerializeField] private GameManager gameManager;
private PlayerMovement _movement;

// 같은 객체에 있는 이동 컴포넌트를 한 번 찾아 저장한다
private void Awake()
{
    _movement = GetComponent<PlayerMovement>();
}
```

플레이 중 대상이 바뀌면 교체 시점에 저장한 참조도 갱신한다.

### 10. 함수 하나에 한 가지 역할을 맡긴다

서로 독립적으로 바뀌는 작업은 함수로 분리한다. 흐름을 읽기 어려울 정도로 잘게 나누지 않는다.

예를 들어 `Update`는 입력을 읽고 이동을 요청하는 순서를 관리한다. 이동 방향 계산은 `ReadMoveInput`에 맡긴다.

### 11. 클래스 내부의 작성 순서를 통일한다

상수 → Inspector 설정 필드 → 일반 private 필드 → 프로퍼티 → 이벤트 → Unity 생명주기 함수 → public 함수 → private 함수 순으로 배치한다.

사용하지 않는 항목은 건너뛴다. `private void Awake()`처럼 Unity가 호출하는 함수는 접근 범위와 관계없이 Unity 생명주기 함수에 둔다.

### 12. 이벤트 구독과 해제를 짝지어 관리한다

같은 대상과 함수로 구독하고 해제한다. 활성화된 동안만 알림을 받는 `MonoBehaviour`는 `OnEnable`과 `OnDisable`을 사용한다. 일반 C# 클래스는 초기화와 정리 시점에 직접 구독하고 해제한다.

아래는 `OnPaused` 이벤트가 있다고 가정한 예시다. `gameManager`는 활성화 전에 연결하며, 활성화 중에는 바뀌지 않는다.

```csharp
// 활성화된 동안 일시정지 알림을 받는다
private void OnEnable()
{
    gameManager.OnPaused += HandlePaused;
}

// 비활성화할 때 구독을 해제해 다음 활성화에서 중복 호출을 막는다
private void OnDisable()
{
    gameManager.OnPaused -= HandlePaused;
}
```

## 주석 작성 기준

처음 읽는 사람이 **누가 상태를 바꾸는지, 왜 이 조건이 필요한지, 순서가 바뀌면 어떤 문제가 생기는지** 따라갈 수 있게 작성한다. 코드만 읽어도 분명한 대입이나 단순 반환은 반복해서 설명하지 않는다.

- **클래스와 인터페이스**는 맡은 책임과 협력 대상을 적는다. 입력을 받아 어느 기능에 무엇을 전달하는지 드러낸다.
- **필드와 상수**는 이름에서 알기 어려운 용도, 단위, 범위, 초기값의 의미를 적는다. 같은 단위를 쓰는 연관 필드는 묶어서 설명한다.
- **함수**는 호출 시점과 역할을 적는다. 매개변수의 의미나 단위, 반환값이 나타내는 성공 조건, 상태 변화가 중요하면 함께 설명한다.
- **조건문**은 해당 조건을 생략했을 때 생기는 오류나 중복 처리를 설명한다. 분기 조건 자체를 한국어로 옮기는 설명은 생략한다.
- **이벤트**는 발생 시점과 이미 확정된 상태를 적는다. 구독하는 쪽에서는 해당 알림이 필요한 이유와 해제 시점을 설명한다.
- **여러 단계가 얽힌 로직**은 순서가 중요한 지점에 주석을 둔다. 앞 단계에서 결정한 값과 다음 단계가 그 값을 사용하는 이유를 연결한다.

클래스와 함수 선언 바로 위에 한국어 `//` 주석을 쓴다. 특성이 있으면 특성 위에 둔다. 코드 주석의 마지막에는 온점을 붙이지 않는다. 동작을 바꿀 때는 관련 주석이 현재 코드와 일치하는지도 확인한다.

### 예시 — 충전 취소 후 해제 입력 처리

`EquipmentState.HandleAttackInput()`에서 아래 조건은 정상적인 해제 입력과 취소 후 들어온 입력을 구분한다.

```csharp
// 충전을 취소한 뒤 들어온 해제 입력과 이미 처리한 해제 입력을 무시한다
if (!released || !_pulseStartTime.HasValue)
    return;
```

## 설계 준수 규칙 (13~15)

[기술 설계서](BLACKOUT_TechnicalDesign.md)를 기준으로 기능 간 책임과 실행 순서를 정한다.

### 13. 상태 변경 책임을 한 곳에 둔다

각 상태를 맡은 기능만 변경 요청을 검증하고 값을 바꾼다. 다른 기능은 값을 조회하거나 변경을 요청한다. 결과가 필요한 요청은 함수를 직접 호출한다. 관련 값이 모두 확정된 뒤 C# 이벤트로 알리며, 구독 순서에 따라 결과가 달라지지 않게 한다.

예를 들어 수리 키트를 쓸 때는 보유 수량과 수리 가능 여부를 먼저 확인한다. 실패하면 두 값을 그대로 유지하고 이유를 반환한다. 성공하면 수량과 내구도를 모두 반영한 뒤 변경 사실을 알린다.

### 14. 게임 로직과 UI를 분리한다

View는 입력과 표시, Presenter는 요청 전달과 표시값 계산, Model은 규칙 검증과 상태 변경을 맡는다. 화면이 닫혀도 게임 규칙은 동작해야 한다. 화면을 다시 열면 현재 값을 즉시 표시한다.

수리 버튼과 단축키는 같은 수리 기능을 호출한다. 화면이 닫힌 동안 내구도가 바뀌었다면 다음 알림을 기다리지 않고 화면을 여는 시점에 최신 내구도를 읽어 표시한다.

### 15. 초기화와 복원 시 중복 처리를 막는다

일반 시작과 테스트 시작에 같은 초기 상태 적용 절차를 사용한다. 순서가 중요한 작업은 필요한 객체가 준비된 뒤 명시적으로 호출한다. 복원 중에는 보상 지급이나 사망 처리를 다시 실행하지 않는다. 모든 기능이 복원을 마치면 한 번만 알리고 화면을 갱신한 뒤 조작을 재개한다.

체크포인트에는 실행 중인 목록과 분리된 복사본을 저장한다. 복원 전에 필요한 대상을 확인하고 입력과 진행 중인 행동을 잠시 멈춘다. 각 기능이 자기 상태를 복원한 뒤 표시값을 다시 계산한다.

같은 기록을 두 번 복원해도 보유 수량과 시설 상태가 같고, 복원 완료 알림은 복원 한 번당 한 번만 전달되어야 한다.
