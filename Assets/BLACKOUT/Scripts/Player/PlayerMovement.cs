using UnityEngine;

namespace Blackout.Gameplay
{
    // 플레이어가 보는 수평 방향으로 이동시키고, 중력과 접지를 처리한다
    [DisallowMultipleComponent]
    [RequireComponent(typeof(CharacterController))]
    public class PlayerMovement : MonoBehaviour
    {
        private const float GroundedVerticalSpeed = -2f;

        [SerializeField, Min(0f)] private float moveSpeed = 4f;

        private CharacterController _controller;
        private float _verticalSpeed;

        private void Awake()
        {
            _controller = GetComponent<CharacterController>();
        }

        // FirstPersonLook.Update가 적용한 회전을 기준으로 이 프레임의 이동을 처리한다
        private void LateUpdate()
        {
            float deltaTime = Time.deltaTime;
            Vector2 moveInput = Vector2.zero;
            bool canWalk = Application.isFocused && Cursor.lockState == CursorLockMode.Locked;
            if (canWalk)
            {
                if (Input.GetKey(KeyCode.A))
                {
                    moveInput.x -= 1f;
                }

                if (Input.GetKey(KeyCode.D))
                {
                    moveInput.x += 1f;
                }

                if (Input.GetKey(KeyCode.S))
                {
                    moveInput.y -= 1f;
                }

                if (Input.GetKey(KeyCode.W))
                {
                    moveInput.y += 1f;
                }
            }

            moveInput = Vector2.ClampMagnitude(moveInput, 1f);
            Vector3 localMove = new Vector3(moveInput.x, 0f, moveInput.y);
            Quaternion yaw = Quaternion.Euler(0f, transform.eulerAngles.y, 0f);
            Vector3 velocity = yaw * localMove * moveSpeed;

            // 바닥에 닿아 있을 때도 약하게 아래로 움직여 다음 프레임의 접지를 유지한다
            if (_controller.isGrounded)
            {
                _verticalSpeed = GroundedVerticalSpeed;
            }
            else
            {
                _verticalSpeed += Physics.gravity.y * deltaTime;
            }

            velocity.y = _verticalSpeed;
            _controller.Move(velocity * deltaTime);
        }
    }
}
