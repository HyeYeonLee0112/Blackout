using UnityEngine;
using UnityEngine.AI;

namespace Blackout.Enemies
{
    // 이동 영역 밖의 목표는 경계까지만 따라가고, 같은 이탈에 한 번만 반응한다
    internal sealed class TrackerBoundary
    {
        private const float ArrivalMargin = 0.25f;
        private const float GroundTolerance = 0.65f;

        private readonly NavMeshAgent _agent;

        internal bool WaitingForEntry { get; private set; }

        internal TrackerBoundary(NavMeshAgent agent)
        {
            _agent = agent;
        }

        // 통로 안에서는 기존 경로 탐색이 장애물을 우회하게 둔다
        internal bool ReachedBoundary(Vector3 target, out Vector3 destination)
        {
            destination = target;
            if (NavMesh.SamplePosition(target, out NavMeshHit ground, GroundTolerance, _agent.areaMask))
            {
                destination = ground.position;
                return false;
            }

            if (!_agent.Raycast(target, out NavMeshHit edge))
                return false;

            destination = edge.position;
            float arrival = _agent.stoppingDistance + ArrivalMargin;
            if (edge.distance > arrival)
                return false;

            WaitingForEntry = true;
            return true;
        }

        // 경계에서 미세하게 움직여도 추적과 복귀가 번갈아 일어나지 않도록 진입 판정을 더 좁게 둔다
        internal bool CheckEntry(Vector3 position)
        {
            if (!NavMesh.SamplePosition(position, out NavMeshHit ground, GroundTolerance, _agent.areaMask))
                return false;

            Vector3 offset = position - ground.position;
            offset.y = 0f;
            if (offset.sqrMagnitude > ArrivalMargin * ArrivalMargin)
                return false;

            WaitingForEntry = false;
            return true;
        }
    }
}
