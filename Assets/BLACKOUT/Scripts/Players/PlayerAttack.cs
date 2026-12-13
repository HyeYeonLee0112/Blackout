using System;
using Blackout.Core;
using Blackout.Interactions;
using UnityEngine;

namespace Blackout.Players
{
    // 피해와 전용 문 개방을 구분해 서로 다른 화면 피드백에 사용한다
    public enum AttackResult
    {
        // 빈 공간, 장애물, 대상의 요청 거부를 모두 포함한다
        None,
        Damaged,
        DoorOpened
    }

    // 장비가 확정한 종류에 따라 한 대상의 피해 또는 문 개방을 처리한다
    [DisallowMultipleComponent]
    public sealed class PlayerAttack : MonoBehaviour
    {
        [SerializeField] private Player player;
        // 카메라 기준 연출 시작점이다. 화면 중앙에서 찾은 대상까지 이 위치에서도 가려지지 않아야 한다
        [SerializeField] private Vector3 startOffset = new Vector3(0.126f, -0.116f, 0.43f);
        // 화면 중앙에서 확인할 최대 거리로 월드 좌표 단위를 사용한다
        [SerializeField, Min(1f)] private float range = 30f;
        // 충전 펄스는 문 개방 전용이므로 피해량 설정은 두 종류만 둔다
        [SerializeField, Min(1)] private int normalDamage = 10;
        [SerializeField, Min(1)] private int pulseDamage = 15;

        // 충돌 결과를 담는 배열을 여러 번 재사용한다. 초기 길이 8은 검사할 대상 수의 상한이 아니다
        private RaycastHit[] _hits = new RaycastHit[8];

        // 공격 종류, 월드 시작점과 도착점, 피해 또는 문 개방 결과를 전달한다
        public event Action<AttackKind, Vector3, Vector3, AttackResult> Resolved;

        // 비용이 처리된 공격만 판정한다
        private void OnEnable()
        {
            player.Equipment.AttackPerformed += Resolve;
        }

        // 다시 켜도 판정이 중복되지 않도록 구독을 해제한다
        private void OnDisable()
        {
            player.Equipment.AttackPerformed -= Resolve;
        }

        // 화면 중앙과 연출 경로의 가림을 모두 확인한 뒤 최종 대상에만 한 번 요청한다
        private void Resolve(AttackKind kind)
        {
            Vector3 origin = transform.position;
            Vector3 start = transform.TransformPoint(startOffset);
            // 카메라와 연출 시작점 사이에 장애물이 있으면 그 너머 대상에 결과를 적용하지 않는다
            if (TryFindSurface(origin, start, out RaycastHit blocked))
            {
                Resolved?.Invoke(kind, origin, blocked.point, AttackResult.None);
                return;
            }

            Vector3 end = origin + transform.forward * range;
            if (TryFindSurface(origin, end, out RaycastHit hit))
                end = hit.point;

            // 대상이 시작점보다 카메라에 가까우면 연출이 뒤로 향하지 않도록 카메라에서 시작한다
            if (Vector3.Dot(end - start, transform.forward) <= 0f)
                start = origin;

            // 연출 시작점에서 도착점까지 다른 물체가 가로막으면 그 물체에서 판정을 끝낸다
            if (TryFindSurface(start, end, out RaycastHit closer))
            {
                hit = closer;
                end = hit.point;
            }

            // 두 경로를 모두 확인한 뒤 한 번만 처리한다. 이후 궤적의 재생과 반환은 결과에 영향을 주지 않는다
            AttackResult result = ApplyResult(hit.collider, kind);
            Resolved?.Invoke(kind, start, end, result);
        }

        // 충전 펄스는 전용 문만 열고 일반탄과 기본 펄스는 피해만 요청한다
        private AttackResult ApplyResult(Collider surface, AttackKind kind)
        {
            if (surface == null)
                return AttackResult.None;

            // 전용 문이 없어도 이 분기에서 끝내야 충전 펄스가 일반 피해로 처리되지 않는다
            if (kind == AttackKind.ChargedPulse)
            {
                PulseDoor door = surface.GetComponentInParent<PulseDoor>();
                return door != null && door.TryOpen() ? AttackResult.DoorOpened : AttackResult.None;
            }

            // 자식에 붙은 충돌 영역도 부모가 관리하는 하나의 체력에 연결한다
            IDamageable target = surface.GetComponentInParent<IDamageable>();
            int damage = kind == AttackKind.Pulse ? pulseDamage : normalDamage;
            return target != null && target.TryTakeDamage(damage) ? AttackResult.Damaged : AttackResult.None;
        }

        // 월드 좌표 구간에서 플레이어와 트리거를 제외하고 가장 가까운 충돌을 반환한다
        private bool TryFindSurface(Vector3 start, Vector3 end, out RaycastHit nearest)
        {
            Vector3 delta = end - start;
            float distance = delta.magnitude;
            nearest = default;
            if (distance <= Mathf.Epsilon)
                return false;

            int count;
            while (true)
            {
                count = Physics.RaycastNonAlloc(start, delta, _hits, distance,
                    Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
                if (count < _hits.Length)
                    break;

                // 버퍼가 가득 차면 가까운 충돌이 빠질 수 있어 늘려서 다시 조회한다
                Array.Resize(ref _hits, _hits.Length * 2);
            }

            for (int i = 0; i < count; i++)
            {
                RaycastHit hit = _hits[i];
                // 결과 배열은 거리순이 아니므로 지금까지 찾은 가장 가까운 거리만 남긴다
                if (hit.distance > distance || hit.collider.transform.IsChildOf(player.transform))
                    continue;

                distance = hit.distance;
                nearest = hit;
            }

            return nearest.collider != null;
        }
    }
}
