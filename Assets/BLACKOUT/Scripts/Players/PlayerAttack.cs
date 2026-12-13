using System;
using Blackout.Core;
using Blackout.Interactions;
using UnityEngine;

namespace Blackout.Players
{
    // 피해와 전용 문 개방을 구분해 서로 다른 화면 피드백에 사용한다
    public enum AttackResult
    {
        None,
        Damaged,
        DoorOpened
    }

    // 장비가 확정한 종류에 따라 한 대상의 피해 또는 문 개방을 처리한다
    [DisallowMultipleComponent]
    public sealed class PlayerAttack : MonoBehaviour
    {
        [SerializeField] private Player player;
        [SerializeField] private Vector3 startOffset = new Vector3(0.126f, -0.116f, 0.43f);
        [SerializeField, Min(1f)] private float range = 30f;
        [SerializeField, Min(1)] private int normalDamage = 10;
        [SerializeField, Min(1)] private int pulseDamage = 15;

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
            if (TryFindSurface(origin, start, out RaycastHit blocked))
            {
                Resolved?.Invoke(kind, origin, blocked.point, AttackResult.None);
                return;
            }

            Vector3 end = origin + transform.forward * range;
            if (TryFindSurface(origin, end, out RaycastHit hit))
                end = hit.point;

            if (Vector3.Dot(end - start, transform.forward) <= 0f)
                start = origin;

            if (TryFindSurface(start, end, out RaycastHit closer))
            {
                hit = closer;
                end = hit.point;
            }

            AttackResult result = ApplyResult(hit.collider, kind);
            Resolved?.Invoke(kind, start, end, result);
        }

        // 충전 펄스는 전용 문만 열고 일반탄과 기본 펄스는 피해만 요청한다
        private AttackResult ApplyResult(Collider surface, AttackKind kind)
        {
            if (surface == null)
                return AttackResult.None;

            if (kind == AttackKind.ChargedPulse)
            {
                PulseDoor door = surface.GetComponentInParent<PulseDoor>();
                return door != null && door.TryOpen() ? AttackResult.DoorOpened : AttackResult.None;
            }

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
                if (hit.distance > distance || hit.collider.transform.IsChildOf(player.transform))
                    continue;

                distance = hit.distance;
                nearest = hit;
            }

            return nearest.collider != null;
        }
    }
}
