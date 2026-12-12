using UnityEngine;

namespace Blackout.Players
{
    // 시점 방향을 기준으로 걷기와 중력을 처리한다
    [DisallowMultipleComponent]
    [RequireComponent(typeof(CharacterController))]
    public class PlayerMovement : MonoBehaviour
    {
        private const float GroundedVerticalSpeed = -2f;

        [SerializeField, Min(0f)] private float moveSpeed = 4f;

        private CharacterController _controller;
        private float _verticalSpeed;

        // 플레이어 몸과 벽, 바닥 사이의 충돌을 처리할 컴포넌트를 가져온다
        private void Awake()
        {
            _controller = GetComponent<CharacterController>();
        }

        // input은 좌우와 앞뒤 방향, jumpPressed는 이번 프레임의 점프 요청, deltaTime은 경과한 초다
        public void Move(Vector2 input, float deltaTime)
        {
            Vector2 direction = Vector2.ClampMagnitude(input, 1f);
            Vector3 walkDirection = transform.right * direction.x + transform.forward * direction.y;
            Vector3 velocity = walkDirection * moveSpeed;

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
