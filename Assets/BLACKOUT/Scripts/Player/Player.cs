using UnityEngine;

namespace Blackout.Players
{
    // 플레이어 입력과 커서 상태를 관리하고 시점 회전 후 같은 방향으로 이동을 요청한다
    [DisallowMultipleComponent]
    [RequireComponent(typeof(FirstPersonLook), typeof(PlayerMovement))]
    public class Player : MonoBehaviour
    {
        private FirstPersonLook _look;
        private PlayerMovement _movement;

        // 공용 프리팹 루트에 있는 시점과 이동 컴포넌트를 한 번만 찾는다
        private void Awake()
        {
            _look = GetComponent<FirstPersonLook>();
            _movement = GetComponent<PlayerMovement>();
        }

        // 커서를 풀어도 낙하와 착지는 매 프레임 처리한다
        private void Update()
        {
            Vector2 moveInput = Vector2.zero;
            bool jumpPressed = false;

            if (UpdateCursorAndCheckInput())
            {
                Vector2 mouseDelta = new Vector2(Input.GetAxisRaw("Mouse X"), Input.GetAxisRaw("Mouse Y"));
                if (_look.isActiveAndEnabled)
                {
                    _look.RotateView(mouseDelta);
                }

                moveInput = ReadMoveInput();
                jumpPressed = Input.GetKeyDown(KeyCode.Space);
            }

            if (_movement.isActiveAndEnabled)
            {
                _movement.Move(moveInput, jumpPressed, Time.deltaTime);
            }
        }

        // Esc와 클릭으로 커서 잠금을 바꾸고, 입력을 받아도 되는 프레임에만 true를 반환한다
        private bool UpdateCursorAndCheckInput()
        {
            if (!Application.isFocused)
            {
                return false;
            }

            if (Input.GetKeyDown(KeyCode.Escape))
            {
                ReleaseCursor();
                return false;
            }

            if (Cursor.lockState == CursorLockMode.Locked)
            {
                return true;
            }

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

        // 화면 중앙에 고정한 커서를 풀고 포인터를 표시한다
        private void ReleaseCursor()
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }
    }
}
