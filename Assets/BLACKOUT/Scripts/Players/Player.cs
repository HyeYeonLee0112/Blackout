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
    public class Player : MonoBehaviour
    {
        // 화물역 인스턴스에서만 연결하고 공용 프리팹은 테스트 씬에서도 단독으로 사용한다
        [SerializeField] private GameManager gameManager;

        private FirstPersonLook _look;
        private PlayerMovement _movement;
        private PlayerInteraction _interaction;

        public EquipmentState Equipment { get; } = new EquipmentState();
        public WeaponMode CurrentWeaponMode => Equipment.Mode;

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

        // 일시정지 중에는 이동을 멈추고 커서만 풀린 경우에는 낙하와 착지를 계속 처리한다
        private void Update()
        {
            bool isGameStopped = gameManager != null && !gameManager.IsPlaying;
            if (isGameStopped)
            {
                Equipment.CancelAttack();
                _interaction.ResetInteraction();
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
                    _look.RotateView(mouseDelta);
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

        // 대기 중인 입력을 취소하고 단독 테스트에서만 커서를 돌려준다
        private void OnDisable()
        {
            Equipment.CancelAttack();
            _interaction.ResetInteraction();
            if (gameManager == null)
            {
                GameCursor.SetLocked(false);
            }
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
