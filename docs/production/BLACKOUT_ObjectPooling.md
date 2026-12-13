# BLACKOUT 오브젝트 풀링 이해하기

화면에 파란 궤적이 열 번 나타났다가 사라졌다. Unity도 게임 오브젝트를 열 번 만들었을까? **앞의 궤적이 완전히 사라진 뒤 다음 궤적을 재생했다면, BLACKOUT은 한 개로 열 번을 보여 줄 수 있다.**

## 1. 오브젝트 풀링이 필요한 이유

같은 효과를 보여 줄 때마다 프리팹(미리 만든 원본)을 복제하고, 끝날 때마다 복제본을 삭제하면 짧은 시간에 생성과 삭제가 반복된다. 한 번 만든 복제본을 꺼 두었다가 다음에 다시 켜면 이 작업을 줄일 수 있다.

이렇게 **사용이 끝난 객체를 보관하고 다음 요청에 다시 빌려주는 방식**을 오브젝트 풀링이라고 한다. 다시 쓸 객체를 관리하는 곳이 풀(pool)이다.

수영장에서 킥판을 빌리는 상황을 떠올려 보자. 한 명이 반납한 뒤 다음 사람이 빌리면 킥판 하나로 충분하다. 두 명이 동시에 쓰려면 두 개가 필요하다. BLACKOUT의 풀은 빈자리가 없을 때 새 복제본을 만들 수도 있다.

| 동작 | 코드 | 의미 |
|---|---|---|
| 빌리기 | `Get()` | 대기 중인 객체 하나를 꺼낸다. 없으면 새로 만든다. |
| 반납하기 | `Release(this)` | 사용을 마친 객체가 자기 자신을 풀에 돌려준다. |
| 숨기기 | `SetActive(false)` | 화면 표시와 해당 객체의 `Update()` 실행을 멈춘다. |

**숨기기만 하면 풀은 반납 사실을 모른다.** 그래서 이 프로젝트에서는 먼저 `Release(this)`를 호출한다. 풀이 반납 처리 함수를 실행하면 그 안에서 객체를 숨긴다.

자주 반복되는 효과에 풀링을 쓰면 생성과 삭제 횟수가 줄어든다. 대신 대기 중인 객체도 메모리를 차지하고, 이전 사용 때 남은 상태를 직접 정리해야 한다. 실제로 프레임 시간이 얼마나 줄었는지는 별도 측정이 필요하다.

## 2. 현재 코드에서 누가 무엇을 맡을까?

아래 파일명은 BLACKOUT 프로젝트의 실제 코드로 연결된다. 처음에는 위에서 아래로 읽고, 반납할 때는 마지막 두 파일을 함께 보면 된다.

| 파일 | 맡은 일 | 먼저 볼 함수 |
|---|---|---|
| [EquipmentState.cs](../../Assets/BLACKOUT/Scripts/Players/EquipmentState.cs) | 자원 사용을 확정한 뒤 어떤 연출이 필요한지 알린다. | `NotifyAttack()` |
| [PlayerAttack.cs](../../Assets/BLACKOUT/Scripts/Players/PlayerAttack.cs) | 경로와 피해·문 개방 결과를 확정해 연출에 알린다. | `Resolve()` |
| [BasicAttackView.cs](../../Assets/BLACKOUT/Scripts/Players/BasicAttackView.cs) | 세 풀을 만들고 알림에 맞는 풀을 고른다. | `CreatePools()`, `ShowAttack()` |
| [BulletPool.cs](../../Assets/BLACKOUT/Scripts/Players/BulletPool.cs) | 한 종류의 복제본을 만들고 빌려주며 반납 처리를 연결한다. | 생성자, `Create()`, `Play()` |
| [BulletFlight.cs](../../Assets/BLACKOUT/Scripts/Players/BulletFlight.cs) | 복제본 한 개의 이동과 잔상을 표시하고, 끝나면 스스로 반납한다. | `Play()`, `Update()`, `ResetForPool()` |

### 모드는 두 개인데 풀은 왜 세 개일까?

풀을 나누는 기준은 **어떤 프리팹을 재사용할지**다. 펄스 모드에는 서로 다른 모양의 연출 두 개가 있다.

| 게임 모드 | 화면에 보이는 연출 | 선택하는 풀 | 원본 프리팹 필드 |
|---|---|---|---|
| 일반 | 일반탄 모델과 궤적 | `_normalPool` | `normalFlightPrefab` |
| 펄스 | 기본 파란 궤적 | `_pulsePool` | `pulseFlightPrefab` |
| 펄스 | 더 넓고 오래 보이는 충전 궤적 | `_chargedPool` | `chargedPulsePrefab` |

세 종류 모두 씬의 `AttackEffects` 아래에 놓인다. 이 부모 오브젝트는 카메라와 따로 움직이므로 이미 재생된 효과가 카메라 회전을 따라가지 않는다. 어떤 복제본을 누구에게 빌려줄지는 각 풀이 따로 관리한다.

## 3. 기본 펄스 한 개를 따라가 보기

### ① 처음에 하나를 만들어 둔다

`BasicAttackView.OnEnable()`은 풀이 없을 때 `CreatePools()`를 호출한다. 여기서 프리팹 세 개를 각각 별도의 `BulletPool`에 전달한다. 아래는 [BulletPool 생성자](../../Assets/BLACKOUT/Scripts/Players/BulletPool.cs)의 핵심 부분이다.

```csharp
_pool = new ObjectPool<BulletFlight>(Create,
    actionOnRelease: flight => flight.ResetForPool(), actionOnDestroy: DestroyFlight,
    defaultCapacity: 1, maxSize: MaxIdleCount);
_pool.Release(_pool.Get());
```

- `ObjectPool<BulletFlight>`는 Unity가 제공하는 풀이다. 꺾쇠 안의 이름은 이 풀이 관리하는 객체의 종류다.
- `Create`는 대기 중인 객체가 없을 때 Unity가 호출할 함수다. 실제 복제는 여기서 `Object.Instantiate(_prefab, _root)`로 일어난다.
- `actionOnRelease`와 `actionOnDestroy`는 각각 반납할 때와 보관하지 않고 제거할 때 실행할 함수다.
- `defaultCapacity: 1`은 보관 목록의 초기 공간을 정한다. 실제로 첫 객체를 만드는 부분은 **마지막 줄 안쪽의 `Get()`** 이다.

마지막 줄을 두 줄로 풀어 쓰면 다음과 같다.

```csharp
BulletFlight first = _pool.Get();
_pool.Release(first);
```

처음에는 풀이 비어 있어서 `Get()`이 `Create()`를 호출한다. 새로 만든 복제본은 `flight.Initialize(_pool)`에서 자신이 돌아갈 풀을 기억한다. 이어서 바로 반납하므로 화면에 표시할 요청이 오기 전부터 한 개가 대기한다. 세 풀이 같은 일을 한 번씩 하니 총 세 개가 준비된다.

### ② 알림을 받고 꺼내 쓴다

`EquipmentState.NotifyAttack()`이 `AttackPerformed`로 실행된 종류를 알린다. `PlayerAttack.Resolve()`가 시작점과 도착점을 구하고 일반탄과 기본 펄스는 피해를, 충전 펄스는 전용 문 개방만 처리한 뒤 `Resolved`로 결과를 알린다. `BasicAttackView.ShowAttack()`은 이 결과를 받아 기본 펄스라면 `_pulsePool`을 선택한다. 효과가 도착하거나 풀에 반환될 때 피해나 문 개방을 다시 처리하지 않는다.

```csharp
// BasicAttackView.ShowAttack()
pool.Play(start, end);

// BulletPool.Play()
_pool.Get().Play(start, destination);
```

두 번째 줄의 `Get()`이 준비해 둔 복제본을 꺼낸다. 그 뒤의 `Play()`는 **꺼낸 복제본의 `BulletFlight.Play()`** 다. 이 함수가 시작 위치와 시간을 새로 기록하고, 도착 여부를 초기화한 뒤 오브젝트를 켠다.

### ③ 이전 궤적을 지우고 새 궤적을 그린다

`TrailRenderer`는 오브젝트가 지나간 위치들을 이어서 잔상을 그리는 Unity 컴포넌트다. 재사용한 복제본은 직전의 도착점에서 새 시작점으로 순간 이동한다. 이전 위치가 남아 있으면 두 위치 사이에 긴 선이 그어질 수 있다.

```csharp
gameObject.SetActive(true);
_trail.Clear();
_trail.emitting = true;
_trail.AddPosition(start);
```

새 위치에서 기존 점들을 비우고, 궤적 생성을 켠 다음 첫 점을 직접 찍는다. 일반탄은 이전 도착 시점에 숨겨 둔 모델도 `model.SetActive(true)`로 다시 켠다.

### ④ 도착한 뒤 잔상이 사라질 때까지 기다린다

`BulletFlight.Update()`는 게임 시간으로 흐른 시간인 `elapsed`를 계산한다. 게임 시간이 멈추면 이동과 반납 대기도 함께 멈춘다.

| 시점 | 화면과 풀의 상태 |
|---|---|
| 이동 중 | 위치가 바뀌며 궤적이 생긴다. 복제본은 사용 중이다. |
| 이동 시간 `duration` 경과 | 새 점 생성을 멈추고 모델이 있으면 숨긴다. 이미 그린 잔상은 아직 보인다. |
| `duration + _trail.time` 경과 | 잔상 유지 시간까지 지났으므로 `_pool.Release(this)`를 호출한다. |

도착 즉시 반납하면 `ResetForPool()`이 남은 궤적까지 지워 버린다. 그래서 **도착 시점과 반납 시점이 다르다.**

### ⑤ 자기 풀에 돌아간다

`this`는 지금 재생을 마친 복제본 자신이다. 생성할 때 연결한 풀에 자신을 돌려주면, 생성자에서 등록한 `ResetForPool()`이 실행된다.

```csharp
_trail.emitting = false;
_trail.Clear();
gameObject.SetActive(false);
```

이제 같은 종류의 요청이 오면 이 복제본을 다시 쓸 수 있다. 반납해도 사용했던 탄약이나 전력은 복구되지 않는다. 여기서 돌려주는 것은 화면 효과다.

## 4. 두 번 연속 재생하면 몇 개가 생길까?

기본 펄스 풀만 살펴보자. A와 B는 복제본을 구분하기 위해 붙인 이름이다.

| 순서 | 사용 중 | 대기 중 | 새 복제 발생 |
|---|---|---|---|
| 첫 준비가 끝남 | 없음 | A | A 생성 |
| 첫 요청 | A | 없음 | 없음 |
| A의 잔상이 사라지기 전에 두 번째 요청 | A, B | 없음 | B 생성 |
| 두 효과가 모두 끝남 | 없음 | A, B | 없음 |
| 세 번째 요청 | 둘 중 하나 | 나머지 하나 | 없음 |

`MaxIdleCount = 8`은 **종류별로 반납 후 보관할 수 있는 개수**다. 같은 종류가 동시에 10개 필요하면 10개까지 만들어 쓸 수 있다. 전부 돌아오면 8개를 보관하고 초과한 2개는 `DestroyFlight()`에서 제거한다.

`BasicAttackView.OnDisable()`은 알림 수신을 해제한다. 풀은 유지되므로 다시 켜도 매번 만들지 않는다. `OnDestroy()`에서는 각 풀의 `Dispose()`로 대기 중인 객체를 정리하고, `AttackEffects`도 제거해 재생 중인 객체까지 정리한다.

### 앞에서 본 `??=`도 풀링일까?

[EquipmentGlow.cs](../../Assets/BLACKOUT/Scripts/Players/EquipmentGlow.cs)의 `_properties ??= new MaterialPropertyBlock();`은 발광 표시용 데이터가 없을 때만 하나 만들어 계속 쓴다. 이런 방식을 캐싱이라고 한다. 여기에는 빌리기와 반납이 없다. 반면 펄스 연출은 여러 개가 동시에 필요할 수 있어 어느 복제본이 대기 중인지 풀에서 관리한다.

## 5. Unity에서 직접 확인하기

1. `CargoStation`을 실행하고 Hierarchy에서 `AttackEffects`를 펼친다. 처음에는 종류별로 한 개씩 비활성 상태로 대기한다.
2. 기본 펄스 연출을 한 번 재생한다. `PulseFlight(Clone)`이 활성화되고 잔상이 끝나면 다시 비활성화되는지 본다.
3. 같은 오브젝트를 선택한 채 잔상이 완전히 사라진 뒤 다시 재생한다. 선택한 오브젝트가 다시 켜지고 자식 수가 그대로면 같은 복제본을 재사용한 것이다.
4. 이전과 다른 방향에서 재생해 본다. 이전 도착점과 새 시작점 사이에 긴 선이 생기지 않아야 한다.

**스스로 설명해 보기**

- 처음에 실제 복제본을 만드는 코드는 어디에 있을까? → `BulletPool.Create()`의 `Object.Instantiate()`다. 최초 호출은 생성자 안의 `Get()`이 유도한다.
- 화면에서 사라졌는데 Hierarchy에 남아 있어도 될까? → 비활성 상태로 다음 요청을 기다리는 중이라면 정상이다.
- 재생을 열 번 하면 복제본도 열 개 필요할까? → 필요한 개수는 잔상까지 포함해 동시에 사용 중인 개수에 달려 있다.
