using UnityEngine;
using UnityEngine.AI;

namespace Blackout.Enemies
{
    // 이동은 경로 탐색이 맡고 Tripo 모델은 실제 이동 속도에 맞춰 제자리 걸음을 재생한다
    [DisallowMultipleComponent]
    [RequireComponent(typeof(NavMeshAgent))]
    public sealed class TrackerLocomotion : MonoBehaviour
    {
        private static readonly int CollapseState = Animator.StringToHash("Base Layer.Collapse");
        private static readonly int WalkRate = Animator.StringToHash("WalkRate");

        [SerializeField] private Animator animator;
        // 원본 동작에서 발이 땅에 닿아 뒤로 이동하는 속도(초당 유닛)를 재생 배속의 기준으로 쓴다
        [SerializeField, Min(0.1f)] private float strideSpeed = 1.25f;
        [SerializeField, Min(0.1f)] private float chaseSpeed = 5f;

        private NavMeshAgent _agent;
        private float _patrolSpeed;

        // 이동 속도는 모델이 아닌 AI 루트의 에이전트에서 읽는다
        private void Awake()
        {
            _agent = GetComponent<NavMeshAgent>();
            _patrolSpeed = _agent.speed;
        }

        // 정지 명령과 도착 직후의 미세한 흔들림이 제자리 걷기로 보이지 않도록 한다
        private void Update()
        {
            float speed = _agent.isStopped ? 0f : _agent.velocity.magnitude;
            animator.SetFloat(WalkRate, speed < 0.08f ? 0f : speed / strideSpeed);
        }

        // 플레이어가 보이는 추적 상태에서만 가속하고 수색과 순찰에는 원래 속도를 사용한다
        internal void SetChasing(bool isChasing)
        {
            _agent.speed = isChasing ? chaseSpeed : _patrolSpeed;
        }

        // 보행 갱신만 끄고 모델은 남겨 한 번 쓰러진 뒤 마지막 자세를 유지한다
        internal void Collapse(bool restoring)
        {
            enabled = false;
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            if (restoring)
                animator.Play(CollapseState, 0, 1f);
            else
                animator.CrossFadeInFixedTime(CollapseState, 0.12f, 0, 0f);
        }
    }
}
