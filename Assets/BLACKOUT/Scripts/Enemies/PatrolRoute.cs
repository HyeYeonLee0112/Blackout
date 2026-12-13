using UnityEngine;

namespace Blackout.Enemies
{
    // 자식 오브젝트의 순서를 순찰 순서로 사용하며 첫 지점의 회전이 시작 시선을 정한다
    [DisallowMultipleComponent]
    public sealed class PatrolRoute : MonoBehaviour
    {
        private enum RouteMode { Loop, PingPong }

        [SerializeField] private RouteMode mode;

        internal Transform StartPoint => transform.GetChild(0);
        internal Enemy Tracker { get; set; }

        // 구역에 배정된 경로에서 생성 대기 중이거나 살아 있는 로봇 수를 반환한다
        internal static int CountRemaining(PatrolRoute[] routes)
        {
            int remaining = 0;
            foreach (PatrolRoute route in routes)
            {
                if (route.Tracker == null || route.Tracker.Health > 0)
                    remaining++;
            }

            return remaining;
        }

        // 현재 목표에 도착한 경우에만 로봇의 지점 번호와 진행 방향을 갱신하고 다음 목적지를 반환한다
        internal Vector3 GetDestination(Vector3 position, ref int index, ref int direction)
        {
            const float arrivalDistance = 0.6f;
            Vector3 target = transform.GetChild(index).position;
            if (Vector3.Distance(position, target) > arrivalDistance)
                return target;

            int count = transform.childCount;
            if (mode == RouteMode.Loop)
            {
                index = (index + 1) % count;
            }
            else
            {
                if (index == count - 1)
                    direction = -1;
                else if (index == 0)
                    direction = 1;

                index += direction;
            }

            return transform.GetChild(index).position;
        }

        // 경로를 선택하면 순환형만 마지막 지점과 첫 지점을 이어서 표시한다
        private void OnDrawGizmosSelected()
        {
            Gizmos.color = mode == RouteMode.Loop ? Color.cyan : Color.yellow;
            for (int i = 0; i < transform.childCount; i++)
            {
                Vector3 point = transform.GetChild(i).position;
                Gizmos.DrawWireSphere(point, 0.3f);
                if (i > 0)
                    Gizmos.DrawLine(transform.GetChild(i - 1).position, point);
                else if (mode == RouteMode.Loop)
                    Gizmos.DrawLine(transform.GetChild(transform.childCount - 1).position, point);
            }
        }
    }
}
