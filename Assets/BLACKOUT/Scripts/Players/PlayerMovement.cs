using UnityEngine;

namespace Blackout.Players
{
    // 걸음과 점프를 하나의 이동량으로 합치고 충돌 결과에 따라 수직 속도를 관리한다
    [DisallowMultipleComponent]
    [RequireComponent(typeof(CharacterController))]
    public class PlayerMovement : MonoBehaviour
    {
        private const float GroundedVerticalSpeed = -2f;

        [SerializeField, Min(0f)] private float moveSpeed = 4f;
        [SerializeField, Min(0.1f)] private float jumpHeight = 0.8f;
        [SerializeField, Min(1f)] private float fallGravityMultiplier = 2f;

        private CharacterController _controller;
        private float _verticalSpeed;
        private bool _riding;

        // 플레이어 몸과 벽, 바닥 사이의 충돌을 처리할 컴포넌트를 가져온다
        private void Awake()
        {
            _controller = GetComponent<CharacterController>();
        }

        // input은 좌우와 앞뒤 방향, jumpPressed는 이번 프레임의 점프 요청, deltaTime은 경과한 초다
        public void Move(Vector2 input, bool jumpPressed, float deltaTime)
        {
            if (_riding)
                return;

            Vector2 direction = Vector2.ClampMagnitude(input, 1f);
            Vector3 walkDirection = transform.right * direction.x + transform.forward * direction.y;
            Vector3 displacement = walkDirection * moveSpeed * deltaTime;
            displacement.y = CalculateVerticalDistance(jumpPressed, deltaTime);

            CollisionFlags contacts = _controller.Move(displacement);
            if ((contacts & CollisionFlags.Above) != 0 && _verticalSpeed > 0f)
            {
                _verticalSpeed = 0f;
            }
        }

        // 승강기 출발과 도착 때 직접 이동을 전환하고 이전 낙하 속도를 초기화한다
        internal void SetRiding(bool riding)
        {
            _riding = riding;
            _verticalSpeed = 0f;
        }

        // 승강판의 프레임 이동량을 월드 좌표로 더한다. 도착한 뒤부터 다시 중력을 적용한다
        internal void Ride(Vector3 displacement)
        {
            transform.position += displacement;
        }

        internal bool IsGrounded => !_riding && _controller.isGrounded;

        // 시작 위치를 바꾸는 동안 충돌 처리를 잠시 끄고 원래 활성 상태로 돌린다
        internal void SetStartPose(Vector3 position, float yaw)
        {
            bool wasEnabled = _controller.enabled;
            _controller.enabled = false;
            transform.SetPositionAndRotation(position, Quaternion.Euler(0f, yaw, 0f));
            _controller.enabled = wasEnabled;
        }

        // 점프 요청과 경과 시간(초)을 받아 이번 프레임에 위아래로 움직일 거리(m)를 구한다
        private float CalculateVerticalDistance(bool jumpPressed, float deltaTime)
        {
            float gravity = Physics.gravity.y;
            if (_controller.isGrounded)
            {
                if (!jumpPressed)
                {
                    // 바닥 쪽으로 약하게 밀어 경사로에서도 접지를 유지한다
                    _verticalSpeed = GroundedVerticalSpeed;
                    return _verticalSpeed * deltaTime;
                }

                _verticalSpeed = Mathf.Sqrt(-2f * gravity * jumpHeight);
            }

            // 하강 중에만 중력을 키워 점프 높이와 내려오는 속도를 따로 조절한다
            if (_verticalSpeed <= 0f)
            {
                gravity *= fallGravityMultiplier;
            }

            // 프레임 시작과 끝의 평균 속도로 이동하면 프레임률에 따른 높이 차이가 줄어든다
            float previousSpeed = _verticalSpeed;
            _verticalSpeed += gravity * deltaTime;
            float averageSpeed = (previousSpeed + _verticalSpeed) * 0.5f;
            return averageSpeed * deltaTime;
        }
    }
}
