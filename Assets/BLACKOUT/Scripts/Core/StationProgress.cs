using Blackout.Enemies;
using Blackout.Interactions;
using Blackout.Players;
using UnityEngine;

namespace Blackout.Core
{
    // 화물역의 서쪽 입구부터 동쪽 관제탑까지 이어지는 구역 순서다
    public enum StationArea { LoadingBay, Corridor, Checkpoint, Lift, Tower }

    // 플레이어의 다음 행동이다. 화면 문구와 실제 시설 조건을 분리한다
    public enum StationGoal
    {
        EnterCorridor, ClearCorridor, ReachGate, RecoverPower, SupplyGate, CrossGate,
        ReachLift, ClearLift, ClimbStairs, ClearTower, ReachConsole, SupplyConsole, Restored
    }

    // 최종 송전 장치에서 진행 상태를 관리한다. 구역을 되돌아가도 완료한 단계는 유지한다
    [DefaultExecutionOrder(50)]
    [DisallowMultipleComponent]
    [RequireComponent(typeof(FacilityPower))]
    public sealed class StationProgress : MonoBehaviour
    {
        [SerializeField] private Player player;
        [SerializeField] private GameManager gameManager;
        [SerializeField] private SecurityGateSocket gate;
        [SerializeField] private Transform corridorEntry;
        [SerializeField] private Transform checkpointEntry;
        [SerializeField] private Transform towerEntry;
        [SerializeField] private PatrolRoute[] liftRoutes;
        [SerializeField] private PatrolRoute[] towerRoutes;

        private FacilityPower _console;
        private bool _enteredCorridor;

        public StationArea Area { get; private set; }
        public StationGoal Goal { get; private set; }
        public int Remaining { get; private set; }

        // 최종 송전 여부는 전력 저장소에서 직접 읽어 별도의 완료 처리를 반복하지 않는다
        private void Awake()
        {
            _console = GetComponent<FacilityPower>();
        }

        // 실행 순서 50에서 적 생성과 QA 시작 위치 적용이 끝난 뒤 저장값을 우선한다
        private void Start()
        {
            gameManager.Checkpoint = new StationCheckpoint(player, gate);
            gameManager.Checkpoint.TryRestore(out _enteredCorridor);
        }

        // 게이트 통과와 이동 판정이 끝난 후 현재 위치와 다음 행동을 갱신한다
        private void LateUpdate()
        {
            Area = GetArea(player.transform.position.x);
            if (Area != StationArea.LoadingBay)
                _enteredCorridor = true;

            Remaining = 0;
            Goal = GetGoal();
            if (gameManager.IsPlaying)
                gameManager.Checkpoint.TrySave(GetStage(), _enteredCorridor);
        }

        // 위치만으로 진행을 건너뛰지 않도록 실제 구역 해금 조건을 따른다
        private StationCheckpoint.Stage GetStage()
        {
            if (gate.HasPassed)
            {
                return PatrolRoute.CountRemaining(liftRoutes) == 0
                    ? StationCheckpoint.Stage.LiftClear
                    : StationCheckpoint.Stage.GatePassed;
            }

            if (_enteredCorridor && gate.Remaining == 0)
                return StationCheckpoint.Stage.CorridorClear;

            return StationCheckpoint.Stage.None;
        }

        // 송전 시점에 남은 조건을 다시 검사한다. null이면 전력 주입을 시도할 수 있다
        internal string GetLockReason()
        {
            if (!gate.HasPassed)
                return "보안 검문소 통과 필요";

            int remaining = PatrolRoute.CountRemaining(liftRoutes) + PatrolRoute.CountRemaining(towerRoutes);
            return remaining > 0 ? $"추적 로봇 {remaining}대 남음" : null;
        }

        // 화물역 진행 축의 월드 좌표 x를 씬에 배치한 구역 경계와 비교한다
        private StationArea GetArea(float x)
        {
            if (x < corridorEntry.position.x)
                return StationArea.LoadingBay;
            if (x < checkpointEntry.position.x)
                return StationArea.Corridor;
            if (x < gate.transform.position.x)
                return StationArea.Checkpoint;
            if (x < towerEntry.position.x)
                return StationArea.Lift;

            return StationArea.Tower;
        }

        // 적이 다른 구역으로 이동해도 처음 배정된 경로를 기준으로 남은 수를 계산한다
        private StationGoal GetGoal()
        {
            if (_console.IsPowered)
                return StationGoal.Restored;
            if (!gate.HasPassed)
                return GetGateGoal();

            Remaining = PatrolRoute.CountRemaining(liftRoutes);
            if (Remaining > 0)
                return Area < StationArea.Lift ? StationGoal.ReachLift : StationGoal.ClearLift;

            Remaining = PatrolRoute.CountRemaining(towerRoutes);
            if (Remaining > 0)
                return Area == StationArea.Tower ? StationGoal.ClearTower : StationGoal.ClimbStairs;

            if (player.Equipment.Power == 0)
                return StationGoal.RecoverPower;

            return Area == StationArea.Tower ? StationGoal.SupplyConsole : StationGoal.ReachConsole;
        }

        // 문이 열려도 통과 전에 전력을 회수하면 다시 주입할 방법을 안내한다
        private StationGoal GetGateGoal()
        {
            if (gate.IsPowered)
                return StationGoal.CrossGate;

            Remaining = gate.Remaining;
            if (Remaining > 0)
                return _enteredCorridor ? StationGoal.ClearCorridor : StationGoal.EnterCorridor;

            if (player.Equipment.Power == 0)
                return StationGoal.RecoverPower;

            return Area == StationArea.Checkpoint ? StationGoal.SupplyGate : StationGoal.ReachGate;
        }
    }
}
