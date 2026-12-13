using UnityEngine;

namespace Blackout.Players
{
    // 기본 공격이 실행된 순간의 모드와 카메라 구도에 맞춰 이동 연출을 시작한다
    [DisallowMultipleComponent]
    public sealed class BasicAttackView : MonoBehaviour
    {
        [SerializeField] private Player player;
        [SerializeField] private BulletFlight normalFlightPrefab;
        [SerializeField] private BulletFlight pulseFlightPrefab;
        [SerializeField] private Vector3 startOffset = new Vector3(0.126f, -0.116f, 0.43f);
        [SerializeField, Min(1f)] private float visualDistance = 30f;

        private readonly RaycastHit[] _hits = new RaycastHit[8];

        // 장비가 실제 비용을 지불한 경우에만 연출을 요청받는다
        private void OnEnable()
        {
            player.Equipment.BasicAttackPerformed += ShowAttack;
        }

        // 화면에서 사라진 장비가 중복 연출을 만들지 않게 한다
        private void OnDisable()
        {
            player.Equipment.BasicAttackPerformed -= ShowAttack;
        }

        // 두 모드 모두 화면 중앙까지 경로를 고정하고 벽 너머로 보이지 않게 제한한다
        private void ShowAttack(WeaponMode mode)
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

            BulletFlight prefab = mode == WeaponMode.Pulse ? pulseFlightPrefab : normalFlightPrefab;
            BulletFlight flight = Instantiate(prefab, start, Quaternion.LookRotation(direction));
            flight.Play(end);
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
