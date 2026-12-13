using UnityEngine;

namespace Blackout.Players
{
    // 공격이 실행된 순간의 종류와 카메라 구도에 맞춰 이동 연출을 시작한다
    [DisallowMultipleComponent]
    public sealed class BasicAttackView : MonoBehaviour
    {
        [SerializeField] private Player player;
        [SerializeField] private BulletFlight normalFlightPrefab;
        [SerializeField] private BulletFlight pulseFlightPrefab;
        [SerializeField] private BulletFlight chargedPulsePrefab;
        [SerializeField] private Vector3 startOffset = new Vector3(0.126f, -0.116f, 0.43f);
        [SerializeField, Min(1f)] private float visualDistance = 30f;

        private readonly RaycastHit[] _hits = new RaycastHit[8];
        private Transform _flightRoot;
        private BulletPool _normalPool;
        private BulletPool _pulsePool;
        private BulletPool _chargedPool;

        // 첫 활성화와 스크립트 재로드 때만 풀을 준비하고 장비의 공격 알림을 받는다
        private void OnEnable()
        {
            if (_normalPool == null)
                CreatePools();

            player.Equipment.AttackPerformed += ShowAttack;
        }

        // 화면에서 사라진 장비가 중복 연출을 만들지 않게 한다
        private void OnDisable()
        {
            player.Equipment.AttackPerformed -= ShowAttack;
        }

        // 플레이어가 사라질 때 대기 중인 연출과 재생 중인 연출을 함께 정리한다
        private void OnDestroy()
        {
            _normalPool?.Dispose();
            _pulsePool?.Dispose();
            _chargedPool?.Dispose();
            if (_flightRoot != null)
                Destroy(_flightRoot.gameObject);
        }

        // 에디터 재로드로 풀 연결을 잃은 이전 연출은 정리하고 카메라와 독립된 위치에 새로 준비한다
        private void CreatePools()
        {
            if (_flightRoot != null)
            {
                _flightRoot.gameObject.SetActive(false);
                Destroy(_flightRoot.gameObject);
            }

            _flightRoot = new GameObject("AttackEffects").transform;
            _normalPool = new BulletPool(normalFlightPrefab, _flightRoot);
            _pulsePool = new BulletPool(pulseFlightPrefab, _flightRoot);
            _chargedPool = new BulletPool(chargedPulsePrefab, _flightRoot);
        }

        // 두 모드 모두 화면 중앙까지 경로를 고정하고 벽 너머로 보이지 않게 제한한다
        private void ShowAttack(AttackKind kind)
        {
            Vector3 start = transform.TransformPoint(startOffset);
            if (TryFindSurface(transform.position, start, out _))
                return;

            Vector3 end = transform.position + transform.forward * visualDistance;
            if (TryFindSurface(transform.position, end, out Vector3 center))
                end = center;

            if (TryFindSurface(start, end, out Vector3 surface))
                end = surface;

            Vector3 direction = end - start;
            if (Vector3.Dot(direction, transform.forward) <= 0f)
                return;

            BulletPool pool = kind switch
            {
                AttackKind.ChargedPulse => _chargedPool,
                AttackKind.Pulse => _pulsePool,
                _ => _normalPool
            };
            pool.Play(start, end);
        }

        // 두 월드 좌표 사이에서 자신의 충돌 영역을 제외한 가장 가까운 표면을 찾는다
        private bool TryFindSurface(Vector3 start, Vector3 end, out Vector3 point)
        {
            Vector3 delta = end - start;
            float distance = delta.magnitude;
            int count = Physics.RaycastNonAlloc(start, delta, _hits, distance,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            point = end;
            bool found = false;
            for (int i = 0; i < count; i++)
            {
                RaycastHit hit = _hits[i];
                if (hit.distance > distance || hit.collider.transform.IsChildOf(player.transform))
                    continue;

                distance = hit.distance;
                point = hit.point;
                found = true;
            }

            return found;
        }
    }
}
