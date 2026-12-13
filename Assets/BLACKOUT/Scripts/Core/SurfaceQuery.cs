using System;
using UnityEngine;

namespace Blackout.Core
{
    // 조준과 상호작용에서 자신의 충돌 영역을 건너뛰고 가장 가까운 표면을 찾는다
    internal sealed class SurfaceQuery
    {
        // 충돌 결과를 담는 배열을 여러 번 재사용한다. 초기 길이 8은 검사할 대상 수의 상한이 아니다
        private RaycastHit[] _hits = new RaycastHit[8];

        // 월드 좌표 구간에서 플레이어와 트리거를 제외하고 가장 가까운 충돌을 반환한다
        internal bool TryFind(Transform owner, Vector3 start, Vector3 end, out RaycastHit nearest)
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
                if (hit.distance > distance || hit.collider.transform.IsChildOf(owner))
                    continue;

                distance = hit.distance;
                nearest = hit;
            }

            return nearest.collider != null;
        }
    }
}
