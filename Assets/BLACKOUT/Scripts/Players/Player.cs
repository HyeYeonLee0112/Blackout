using Blackout.Core;
using UnityEngine;

namespace Blackout.Players
{
    // 플레이어 입력과 커서 상태를 관리하고 시점 회전 후 같은 방향으로 이동을 요청한다
    [DisallowMultipleComponent]
    [RequireComponent(typeof(FirstPersonLook), typeof(PlayerMovement))]
    public class Player : MonoBehaviour
    {
        // 화물역 인스턴스에서만 연결하고 공용 프리팹은 테스트 씬에서도 단독으로 사용한다
        [SerializeField] private GameManager gameManager;

        private FirstPersonLook _look;
        private PlayerMovement _movement;

        // 공용 프리팹 루트에 있는 시점과 이동 컴포넌트를 한 번만 찾는다
        private void Awake()
        {
            _look = GetComponent<FirstPersonLook>();
            _movement = GetComponent<PlayerMovement>();
        }

        // 일시정지 중에는 이동을 멈추고 커서만 풀린 경우에는 낙하와 착지를 계속 처리한다
        private void Update()
        {
            bool isGameStopped = gameManager != null && !gameManager.IsPlaying;
            if (isGameStopped)
                return;

            Vector2 moveInput = Vector2.zero;
            bool isJumpPressed = false;

            if (UpdateCursorAndCheckInput())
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
        }

        // hasFocus가 false이면 게임 창을 벗어났으므로 커서를 돌려준다
        private void OnApplicationFocus(bool hasFocus)
        {
            if (!hasFocus)
            {
                ReleaseCursor();
            }
        }

        // 플레이어가 비활성화되면 화면 밖에서도 마우스를 쓸 수 있게 한다
        private void OnDisable()
        {
            ReleaseCursor();
        }

        // Esc와 클릭으로 커서 잠금을 바꾸고, 입력을 받아도 되는 프레임에만 true를 반환한다
        private bool UpdateCursorAndCheckInput()
        {
            if (!Application.isFocused)
                return false;

            if (Input.GetKeyDown(KeyCode.Escape))
            {
                ReleaseCursor();
                return false;
            }

            if (Cursor.lockState == CursorLockMode.Locked)
                return true;

            if (Input.GetMouseButtonDown(0))
            {
                Cursor.lockState = CursorLockMode.Locked;
                Cursor.visible = false;
            }

            return false;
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

        // 화면 중앙에 고정한 커서를 풀고 포인터를 표시한다
        private void ReleaseCursor()
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }
    }
}
