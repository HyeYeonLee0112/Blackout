using Blackout.Enemies;
using Blackout.Interactions;
using Blackout.Players;
using UnityEngine;

namespace Blackout.Core
{
    // 화물 승강장 전용 길 안내. 목표 판정에는 실제 승강기와 플레이어의 상태만 사용한다
    [System.Serializable]
    internal sealed class LiftRoute
    {
        [SerializeField] private FreightLift lift;
        [SerializeField] private Collider stairs;
        [SerializeField] private Vector3 corridor;
        [SerializeField] private Vector3 doorway;
        [SerializeField] private Vector3 towerApproach;

        internal Vector3? Target { get; private set; }

        // 상층 순찰 로봇은 승강 전 목표에서 제외하되 전체 클리어 조건에는 그대로 포함한다
        internal StationGoal GetGoal(Player player, PatrolRoute[] routes, out int remaining)
        {
            Vector3 position = player.transform.position;
            Target = null;
            remaining = 0;
            if (lift.IsMoving)
                return StationGoal.LiftMoving;

            float upperFloor = lift.UpperStop.y - 0.5f;
            bool upstairs = position.y >= upperFloor;
            foreach (PatrolRoute route in routes)
            {
                if (!upstairs && route.StartPoint.position.y >= upperFloor)
                    continue;
                if (route.Tracker == null || route.Tracker.Health > 0)
                    remaining++;
            }

            if (remaining > 0)
                return StationGoal.ClearLift;

            // 점검 계단도 정상 경로다. 중간에서 재개해도 제어실로 돌아가라는 안내가 뜨지 않게 한다
            Bounds ramp = stairs.bounds;
            if (!upstairs && position.y > ramp.min.y + 0.25f && ramp.Contains(position))
                return Guide(StationGoal.AscendStairs, new Vector3(ramp.max.x, ramp.max.y, ramp.center.z));

            if (upstairs)
                return Guide(StationGoal.UpperPassage, ApproachTower(position, ramp));

            FacilityPower power = lift.Circuit;
            bool inside = position.x > doorway.x && position.z > corridor.z;
            if (!power.IsPowered)
            {
                remaining = power.Amount;
                if (lift.NeedsReserve)
                    return inside
                        ? Guide(StationGoal.EmergencySupply, lift.SupplyPosition)
                        : Guide(StationGoal.FindControlRoom, ApproachRoom(position));

                // 실내에서는 가까운 단자로, 밖에서는 승강판으로 안내한다.
                if (inside)
                    return Guide(StationGoal.ChargeLift, lift.transform.position);
            }

            // 제어실과 승강판 사이에 벽이 있으므로 출입구를 거쳐 되돌아간다
            if (inside)
                return Guide(StationGoal.LeaveControlRoom, doorway + Vector3.left);
            StationGoal approach = power.IsPowered ? StationGoal.ReachPlatform : StationGoal.ChargeAtPlatform;
            if (position.z > corridor.z && position.x > corridor.x + 1f)
                return Guide(approach, new Vector3(corridor.x, 0f, doorway.z));
            if (position.z > lift.LowerStop.z + 3f)
                return Guide(approach, new Vector3(corridor.x, 0f, lift.LowerStop.z));

            if (!power.IsPowered)
                return Guide(StationGoal.ChargeAtPlatform, lift.IsUpper ? lift.CallPoint : lift.LowerStop);

            return lift.IsUpper
                ? Guide(StationGoal.CallLift, lift.CallPoint)
                : Guide(StationGoal.BoardLift, lift.LowerStop);
        }

        // 계단 끝과 관제탑 사이의 좁은 길에서는 난간을 먼저 벗어나 문 중앙에 맞춰 꺾는다
        private Vector3 ApproachTower(Vector3 position, Bounds ramp)
        {
            float aisleX = ramp.max.x + 1f;
            if (position.z >= ramp.min.z && position.x < aisleX - 0.5f)
                return new Vector3(aisleX, ramp.max.y, ramp.center.z);
            if (position.z > towerApproach.z + 1.3f)
                return new Vector3(aisleX, ramp.max.y, towerApproach.z);
            return towerApproach;
        }

        // 1층 난간 바깥쪽 통로를 따라 입구 앞까지 유도한 뒤 실내로 방향을 꺾는다
        private Vector3 ApproachRoom(Vector3 position)
        {
            if (position.z < corridor.z && position.x > corridor.x + 1f)
                return new Vector3(corridor.x, 0f, position.z);
            if (position.z < doorway.z - 1.2f)
                return new Vector3(corridor.x, 0f, doorway.z);
            return doorway + Vector3.right;
        }

        private StationGoal Guide(StationGoal goal, Vector3 target)
        {
            Target = target;
            return goal;
        }
    }
}
