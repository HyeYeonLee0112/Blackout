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

        private NavMeshAgent _agent;
        private Enemy _enemy;
        private Quaternion _restRotation;
        private float _lean;
        private float _recoveryStart;
        private float _recoveryDuration;

        // 이동 속도는 모델이 아닌 AI 루트의 에이전트에서 읽는다
        private void Awake()
        {
            _agent = GetComponent<NavMeshAgent>();
            _enemy = GetComponent<Enemy>();
            _restRotation = animator.transform.localRotation;
        }

        // 정지 명령과 도착 직후의 미세한 흔들림이 제자리 걷기로 보이지 않도록 한다
        private void Update()
        {
            float speed = _agent.isStopped ? 0f : _agent.velocity.magnitude;
            // 돌진은 경로 탐색을 멈추고 직접 이동하므로 발걸음도 별도로 이어 준다.
            float rate = _enemy.State == Enemy.Phase.Dash ? 2.4f : speed / strideSpeed;
            animator.SetFloat(WalkRate, rate < 0.06f ? 0f : rate, 0.09f, Time.deltaTime);
        }

        internal void BeginRecovery(float duration)
        {
            _recoveryStart = Time.time;
            _recoveryDuration = Mathf.Max(0.01f, duration);
        }

        // 판정과 경로를 유지하기 위해 모델에만 예비 동작과 반동을 적용한다.
        private void LateUpdate()
        {
            float target = _enemy.State switch
            {
                Enemy.Phase.Warning => -6f,
                Enemy.Phase.DashWarning => 7f,
                Enemy.Phase.Dash => 13f,
                Enemy.Phase.Recovery => RecoveryLean(),
                _ => 0f
            };
            _lean = Mathf.Lerp(_lean, target, 1f - Mathf.Exp(-16f * Time.deltaTime));
            animator.transform.localRotation = _restRotation * Quaternion.Euler(_lean, 0f, 0f);
        }

        private float RecoveryLean()
        {
            float t = Mathf.Clamp01((Time.time - _recoveryStart) / _recoveryDuration);
            return 12f * Mathf.Cos(t * Mathf.PI * 2f) * (1f - t);
        }

        // 보행 갱신만 끄고 모델은 남겨 한 번 쓰러진 뒤 마지막 자세를 유지한다
        internal void Collapse(bool restoring)
        {
            enabled = false;
            animator.transform.localRotation = _restRotation;
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            if (restoring)
                animator.Play(CollapseState, 0, 1f);
            else
                animator.CrossFadeInFixedTime(CollapseState, 0.12f, 0, 0f);
        }
    }
}
