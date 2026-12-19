using System;
using Blackout.Core;
using Blackout.Interactions;
#if UNITY_EDITOR
using Blackout.Debugging;
#endif
using UnityEngine;

namespace Blackout.Players
{
    // 같은 장비에서 선택할 수 있는 두 가지 모드
    public enum WeaponMode
    {
        Normal,
        Pulse
    }

    // 게임 상태에 따라 입력을 읽고 시점 회전 후 같은 방향으로 이동을 요청한다
    [DisallowMultipleComponent]
    [RequireComponent(typeof(FirstPersonLook), typeof(PlayerMovement), typeof(PlayerInteraction))]
    public class Player : MonoBehaviour, IDamageable
    {
        // 화물역 인스턴스에서만 연결하고 공용 프리팹은 테스트 씬에서도 단독으로 사용한다
        [SerializeField] private GameManager gameManager;
        [SerializeField] private SurvivalSettings survivalSettings;

        // 손상량 0으로 시작하므로 HUD가 먼저 켜져도 최대 내구도를 바로 읽을 수 있다
        private int _damageTaken;

        private FirstPersonLook _look;
        private PlayerMovement _movement;
        private PlayerInteraction _interaction;

        public EquipmentState Equipment { get; } = new EquipmentState();
        public MaterialInventory Inventory { get; } = new MaterialInventory();
        public bool IsInventoryOpen => gameManager != null && gameManager.CurrentState == GameState.Inventory;
        private bool CanManageInventory => IsInventoryOpen && isActiveAndEnabled && !IsDead;
        public WeaponMode CurrentWeaponMode => Equipment.Mode;

        public int MaxDurability => survivalSettings.MaxDurability;
        public int Durability => MaxDurability - _damageTaken;
        public bool IsDead => Durability == 0;

        // 일시정지와 결과 화면에서는 지연된 피해나 수리 요청을 무시한다
        private bool CanChangeDurability => isActiveAndEnabled && !IsDead
            && (gameManager == null || gameManager.IsPlaying);

        // 변경과 실패 처리를 확정한 뒤 실제 증감량을 HUD에 전달한다
        public event Action<int> DurabilityChanged;
        internal GameManager Game => gameManager;
        internal event Action<string, StationArea> CheckpointNotice;

        internal bool CanSavePosition => !IsDead && _movement.IsGrounded;

        // 씬을 다시 불러올 때 이전 플레이어의 참조 대신 값만 전달한다
        [System.Serializable]
        internal struct Snapshot
        {
            public Vector3 Position;
            public float Yaw, Pitch;
            public int Damage, Ammo, Power, PowerCapacity, Kits;
            public WeaponMode Mode;
            public int Metal, Fabric, AmmoParts, Wire, Tool;
            public int WorklightProgress;
            internal MaterialBundle Materials => new MaterialBundle(Metal, Fabric, AmmoParts, Wire, Tool);

            internal Snapshot(Player player)
            {
                Position = player.transform.position;
                Yaw = player.transform.eulerAngles.y;
                Pitch = player._look.CurrentPitch;
                Damage = player._damageTaken;
                Ammo = player.Equipment.Ammo;
                Power = player.Equipment.Power;
                PowerCapacity = player.Equipment.PowerCapacity;
                Mode = player.Equipment.Mode;
                MaterialBundle stock = player.Inventory.Stock;
                Metal = stock.Metal;
                Fabric = stock.Fabric;
                AmmoParts = stock.AmmoParts;
                Wire = stock.Wire;
                Tool = stock.Tool;
                Kits = player.Inventory.RepairKits;
                WorklightProgress = player.Inventory.WorklightProgress;
            }
        }

        // 공용 프리팹 루트에 있는 시점과 이동 컴포넌트를 한 번만 찾는다
        private void Awake()
        {
            _look = GetComponent<FirstPersonLook>();
            _movement = GetComponent<PlayerMovement>();
            _interaction = GetComponent<PlayerInteraction>();
        }

#if UNITY_EDITOR
        // 이동과 시점 컴포넌트의 Awake가 끝난 뒤 첫 입력 전에 시작 위치를 적용한다
        private void Start()
        {
            if (gameManager == null || gameManager.TestPreset == null)
                return;

            TestPreset preset = gameManager.TestPreset;
            Transform point = preset.ResolveSpawnPoint(gameManager.SpawnPointsRoot);
            if (point == null)
            {
                Debug.LogWarning($"테스트 시작 지점 '{preset.SpawnPointName}'이 없거나 중복되어 기본 위치에서 시작합니다.", preset);
                return;
            }

            float yaw = point.eulerAngles.y + preset.YawOffset;
            _movement.SetStartPose(point.position, yaw);
            _look.SetPitch(preset.CameraPitch);

            // 첫 이동 전에 플레이어와 카메라에서 실제 적용된 값을 읽는다
            Debug.Log($"[QA] {preset.name} | 시작 지점 {point.name} | 위치 {transform.position:F3} | "
                + $"좌우 {transform.eulerAngles.y:F2}° | 카메라 상하 {_look.CurrentPitch:F2}°", this);
        }
#endif

        // 다음 프레임의 입력 처리보다 먼저 일시정지와 종료를 감지한다
        private void OnEnable()
        {
            if (gameManager != null)
                gameManager.StateChanged += OnGameStateChanged;
        }

        // 일시정지 중에는 이동을 멈추고 커서만 풀린 경우에는 낙하와 착지를 계속 처리한다
        private void Update()
        {
            bool isGameStopped = gameManager != null && !gameManager.IsPlaying;
            if (isGameStopped || IsDead)
            {
                CancelPendingInput();
                return;
            }

            Vector2 moveInput = Vector2.zero;
            bool isJumpPressed = false;

            bool canReadInput = gameManager != null
                ? gameManager.CanReadPlayerInput
                : GameCursor.CanReadStandaloneInput();

            if (canReadInput)
            {
                Vector2 mouseDelta = new Vector2(Input.GetAxisRaw("Mouse X"), Input.GetAxisRaw("Mouse Y"));
                if (_look.isActiveAndEnabled)
                {
                    float sensitivity = gameManager != null
                        ? gameManager.Settings.Sensitivity
                        : GameSettings.DefaultSensitivity;
                    _look.RotateView(mouseDelta * sensitivity);
                }

                moveInput = ReadMoveInput();
                isJumpPressed = Input.GetKeyDown(KeyCode.Space);
            }

            if (_movement.isActiveAndEnabled)
            {
                _movement.Move(moveInput, isJumpPressed, Time.deltaTime);
            }

            HandleEquipmentInput(canReadInput);

            // 이번 프레임의 시점과 이동을 모두 반영한 위치에서 대상을 찾는다
            if (canReadInput && _interaction.isActiveAndEnabled)
            {
                _interaction.RefreshTarget();
                _interaction.HandleInput(Input.GetKeyDown(KeyCode.E), Input.GetKey(KeyCode.E), Time.timeAsDouble);
            }
            else
            {
                _interaction.ResetInteraction();
            }
        }

        // 조작이 허용된 프레임에만 입력을 전달하며 모드 전환을 클릭보다 먼저 처리한다
        private void HandleEquipmentInput(bool canReadInput)
        {
            if (!canReadInput)
            {
                Equipment.CancelAttack();
                return;
            }

            if (Input.GetKeyDown(KeyCode.R))
            {
                Equipment.ToggleMode();
                return;
            }

            Equipment.HandleAttackInput(Input.GetMouseButtonDown(0), Input.GetMouseButtonUp(0), Time.timeAsDouble);
        }

        // 상태 변경 구독을 해제하고 단독 테스트에서만 커서를 돌려준다
        private void OnDisable()
        {
            if (gameManager != null)
                gameManager.StateChanged -= OnGameStateChanged;
            else
                GameCursor.SetLocked(false);

            CancelPendingInput();
        }

        // 게임이 멈춘 순간 진행 중인 입력을 지워 재개 직후 이전 키 해제가 실행되지 않게 한다
        private void OnGameStateChanged(GameState state)
        {
            if (state != GameState.Playing)
                CancelPendingInput();
        }

        // 전력 충전과 단자 주입, 회수 및 수색 진행을 자원 변동 없이 취소한다
        private void CancelPendingInput()
        {
            Equipment.CancelAttack();
            _interaction.ResetInteraction();
        }

        // 새 씬의 시작 위치를 덮어쓴다. 피해나 수색 보상 이벤트는 재생하지 않는다
        internal void Restore(Snapshot saved)
        {
            _movement.SetStartPose(saved.Position, saved.Yaw);
            _look.SetPitch(saved.Pitch);
            _damageTaken = saved.Damage;
            Inventory.Restore(saved.Materials, saved.Kits, saved.WorklightProgress);
            Equipment.Restore(saved.Ammo, saved.Power, saved.Mode, saved.PowerCapacity);
            DurabilityChanged?.Invoke(0);
        }

        internal void NotifyCheckpoint(string message, StationArea area) => CheckpointNotice?.Invoke(message, area);

        // 닫기 버튼과 키보드가 같은 상태 전환을 사용한다
        public void CloseInventory() => gameManager?.CloseInventory();

        // 닫힌 보관함이나 사망 상태에서 들어온 요청은 무시한다
        public bool TryCraft(Recipe recipe, out string reason)
        {
            reason = "제작 불가";
            if (!CanManageInventory)
                return false;

            return Inventory.TryCraft(recipe, this, out reason);
        }

        // 보유량과 사용 가능 여부는 효과를 적용하는 시점에 다시 확인한다
        public bool TryUse(Recipe recipe, out string reason)
        {
            reason = "사용 불가";
            if (!CanManageInventory)
                return false;

            return Inventory.TryUse(recipe, this, out reason);
        }

        // 남은 내구도 안에서만 피해를 반영하고 실제로 감소한 경우에만 true를 반환한다
        public bool TryTakeDamage(int amount)
        {
            if (amount <= 0 || !CanChangeDurability)
                return false;

            int damage = Mathf.Min(amount, Durability);
            _damageTaken += damage;

            // 사망 상태를 먼저 확정해 같은 프레임에 다시 들어오는 피해와 회복을 차단한다
            if (IsDead)
            {
                CancelPendingInput();
                if (gameManager != null)
                    gameManager.Fail();
            }

            DurabilityChanged?.Invoke(-damage);
            return true;
        }

        // 수리량을 손상된 만큼으로 제한한다. 수리할 수 없으면 아이템을 소비하지 않도록 false를 반환한다
        public bool TryRepair(int amount)
        {
            if (amount <= 0 || _damageTaken == 0)
                return false;
            if (!CanChangeDurability && !CanManageInventory)
                return false;

            int restored = Mathf.Min(amount, _damageTaken);
            _damageTaken -= restored;
            DurabilityChanged?.Invoke(restored);
            return true;
        }

        // A와 D는 좌우, W와 S는 앞뒤 입력으로 읽는다. 반대 키를 함께 누르면 서로 상쇄된다
        private Vector2 ReadMoveInput()
        {
            Vector2 input = Vector2.zero;
            if (Input.GetKey(KeyCode.A))
            {
                input.x -= 1f;
            }
            if (Input.GetKey(KeyCode.D))
            {
                input.x += 1f;
            }
            if (Input.GetKey(KeyCode.W))
            {
                input.y += 1f;
            }
            if (Input.GetKey(KeyCode.S))
            {
                input.y -= 1f;
            }

            return input;
        }
    }
}
