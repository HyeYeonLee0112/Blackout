using UnityEngine;

namespace Blackout.Players
{
    // 공격이 실행된 순간의 종류와 카메라 구도에 맞춰 이동 연출을 시작한다
    [DisallowMultipleComponent]
    public sealed class BasicAttackView : MonoBehaviour
    {
        [SerializeField] private PlayerAttack attack;
        [SerializeField] private BulletFlight normalFlightPrefab;
        [SerializeField] private BulletFlight pulseFlightPrefab;
        [SerializeField] private BulletFlight chargedPulsePrefab;

        private Transform _flightRoot;
        private BulletPool _normalPool;
        private BulletPool _pulsePool;
        private BulletPool _chargedPool;

        // 첫 활성화와 스크립트 재로드 때만 풀을 준비하고 공격 판정 결과를 받는다
        private void OnEnable()
        {
            if (_normalPool == null)
                CreatePools();

            attack.Resolved += ShowAttack;
        }

        // 화면에서 사라진 장비가 중복 연출을 만들지 않게 한다
        private void OnDisable()
        {
            attack.Resolved -= ShowAttack;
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

        // 판정한 구간의 연출만 재생하고 피해와 문 개방 표시는 화면 피드백에 맡긴다
        private void ShowAttack(AttackKind kind, Vector3 start, Vector3 end, AttackResult result)
        {
            if (Vector3.Dot(end - start, transform.forward) <= 0f)
                return;

            BulletPool pool = kind switch
            {
                AttackKind.ChargedPulse => _chargedPool,
                AttackKind.Pulse => _pulsePool,
                _ => _normalPool
            };
            pool.Play(start, end);
        }
    }
}
