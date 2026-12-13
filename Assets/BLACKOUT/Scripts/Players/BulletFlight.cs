using UnityEngine;
using UnityEngine.Pool;

namespace Blackout.Players
{
    // 일반탄은 모델과 궤적을 함께 이동하고 펄스는 궤적만 표시한다
    [DisallowMultipleComponent]
    [RequireComponent(typeof(TrailRenderer))]
    public sealed class BulletFlight : MonoBehaviour
    {
        [SerializeField] private GameObject model;
        [SerializeField, Min(0.01f)] private float duration = 0.22f;

        private IObjectPool<BulletFlight> _pool;
        private TrailRenderer _trail;
        private Vector3 _start;
        private Vector3 _destination;
        private double _startedAt;
        private bool _arrived;

        // 새 인스턴스를 만들 때만 궤적 컴포넌트를 찾는다
        private void Awake()
        {
            _trail = GetComponent<TrailRenderer>();
        }

        // 게임 시간으로 이동과 잔상 대기를 처리해 일시정지 중에는 함께 멈춘다
        private void Update()
        {
            float elapsed = (float)(Time.timeAsDouble - _startedAt);
            if (!_arrived)
            {
                float t = Mathf.Clamp01(elapsed / duration);
                transform.position = Vector3.Lerp(_start, _destination, t * t);
                if (elapsed < duration)
                    return;

                _arrived = true;
                _trail.emitting = false;
                if (model != null)
                    model.SetActive(false);
            }

            if (elapsed >= duration + _trail.time)
                _pool.Release(this);
        }

        // 생성 시 자신을 소유한 풀에만 반환하도록 연결한다
        internal void Initialize(IObjectPool<BulletFlight> pool)
        {
            _pool = pool;
        }

        // 새 월드 좌표로 옮긴 다음 이전 위치의 잔상을 지우고 재생을 시작한다
        internal void Play(Vector3 start, Vector3 destination)
        {
            _start = start;
            _destination = destination;
            _startedAt = Time.timeAsDouble;
            _arrived = false;
            transform.SetPositionAndRotation(start, Quaternion.LookRotation(destination - start));
            if (model != null)
                model.SetActive(true);

            gameObject.SetActive(true);
            _trail.Clear();
            _trail.emitting = true;
            _trail.AddPosition(start);
        }

        // 보관 중에는 궤적 생성과 프레임 갱신을 모두 중단한다
        internal void ResetForPool()
        {
            _trail.emitting = false;
            _trail.Clear();
            gameObject.SetActive(false);
        }
    }
}
