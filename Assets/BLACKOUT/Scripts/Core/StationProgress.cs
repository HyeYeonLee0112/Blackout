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
        ReachLift, ClearLift, ClimbStairs, ClearTower, ReachConsole, SupplyConsole, Restored,
        Guard, Cool, ResetCooler, OpeningCore, RearCore, Shutdown, PrepareGuardian,
        FindControlRoom, EmergencySupply, ChargeLift, LeaveControlRoom, ReachPlatform,
        CallLift, BoardLift, LiftMoving, UpperPassage, AscendStairs, ChargeAtPlatform
    }

    // 최종 송전 장치에서 진행 상태를 관리한다. 구역을 되돌아가도 완료한 단계는 유지한다
    [DefaultExecutionOrder(50)]
    [DisallowMultipleComponent]
    [RequireComponent(typeof(FacilityPower))]
    public sealed class StationProgress : MonoBehaviour
    {
        [SerializeField] private Player player;
        [SerializeField] private GameManager gameManager;
        [SerializeField] private GameObject onlineGrid;
        [SerializeField] private GameObject offlineGrid;
        [SerializeField] private SecurityGateSocket gate;
        [SerializeField] private FacilityPower coolingCircuit;
#if UNITY_EDITOR
        [Header("QA 환경 초기화")]
        [SerializeField] private FacilityPower leftCircuit;
        [SerializeField] private FacilityPower rightCircuit;
        [SerializeField] private Blackout.Environment.BlackoutControlTowerPreview tower;
#endif
        [SerializeField] private Transform corridorEntry;
        [SerializeField] private Transform checkpointEntry;
        [SerializeField] private Transform towerEntry;
        [SerializeField] private LiftRoute liftRoute;
        [SerializeField] private PatrolRoute[] liftRoutes;
        [SerializeField] private PatrolRoute[] towerRoutes;

        [SerializeField] private TowerGuardian guardianPrefab;
        [SerializeField] private Transform guardianAnchor;
        [SerializeField] private GameObject coolingActive;
        [SerializeField] private GameObject coolingIdle;
        [SerializeField] private GameObject[] towerAlerts;

        private TowerGuardian _guardian;
        private FacilityPower _console;
        private bool _enteredCorridor;

        internal TowerGuardian Guardian => _guardian;
        public StationArea Area { get; private set; }
        public StationGoal Goal { get; private set; }
        public int Remaining { get; private set; }
        public Vector3? GuidanceTarget { get; private set; }

        // 최종 송전 장치의 전력 저장소를 연결한다
        private void Awake()
        {
            _console = GetComponent<FacilityPower>();
            _guardian = Instantiate(guardianPrefab, guardianAnchor.position, Quaternion.Euler(0f, -90f, 0f), guardianAnchor);
            _guardian.Initialize(gameManager, player, coolingCircuit);
        }

        // 최종 단자가 실제로 전력을 받은 순간에만 결과를 확정한다
        private void OnEnable()
        {
            _console.Changed += CompleteTransmission;
        }

        // 에디터에서 플레이 중 코드를 다시 불러오면 일반 C# 객체의 연결이 사라질 수 있다
        private StationCheckpoint Checkpoint => gameManager.Checkpoint ??= new StationCheckpoint(player, gate);

        // 실행 순서 50에서 적 생성과 QA 시작 위치 적용이 끝난 뒤 저장값을 우선한다
        private void Start()
        {
            if (Checkpoint.TryRestore(out _enteredCorridor))
            {
#if UNITY_EDITOR
                RefreshTower();
#endif
                return;
            }

#if UNITY_EDITOR
            if (gameManager.TestPreset != null)
                ApplyEnvironment(gameManager.TestPreset);
#endif
        }

#if UNITY_EDITOR
        // 프리셋은 새 게임에만 적용한다. 실제 전력 저장소에서 읽은 상태로 통행과 시설 표시를 맞춘다
        private void ApplyEnvironment(Blackout.Debugging.TestPreset preset)
        {
            FacilityPower gatePower = gate.GetComponent<FacilityPower>();
            gatePower.Restore(preset.IsGatePowered ? gatePower.Capacity : 0);
            gate.Restore(false);
            leftCircuit.Restore(preset.IsLeftPowered ? leftCircuit.Capacity : 0);
            rightCircuit.Restore(preset.IsRightPowered ? rightCircuit.Capacity : 0);
            coolingCircuit.Restore(preset.IsCooling ? coolingCircuit.Capacity : 0);
            _console.Restore(preset.IsRestored ? _console.Capacity : 0);

            RefreshTower();
            Debug.Log($"[QA] {preset.name} | 보안문 전력 {gate.IsPowered} · 통행 {gate.CanPass} | "
                + $"관제탑 좌 {leftCircuit.IsPowered} · 우 {rightCircuit.IsPowered} | "
                + $"냉각 {coolingCircuit.Amount}/{coolingCircuit.Capacity} | 송전 {_console.IsPowered}", this);
        }

        // 재시도 때도 프리셋의 초기값이 아닌 실제 시설의 현재 전력량을 읽는다
        private void RefreshTower()
        {
            tower.SetState(leftCircuit.IsPowered, rightCircuit.IsPowered, coolingCircuit.IsPowered, _console.IsPowered);
        }
#endif

        // 재시작할 때 이전 씬의 송전 알림을 해제한다
        private void OnDisable()
        {
            _console.Changed -= CompleteTransmission;
        }

        // 화면 표시와 무관하게 도시 전력망을 켜고 게임 진행을 멈춘다
        private void CompleteTransmission()
        {
            if (!_guardian.Defeated)
                return;
            if (!_console.IsPowered || !gameManager.IsPlaying)
                return;

            offlineGrid.SetActive(false);
            onlineGrid.SetActive(true);
            gameManager.ClearGame();
        }

        // 게이트 통과와 이동 판정이 끝난 후 현재 위치와 다음 행동을 갱신한다
        private void LateUpdate()
        {
            Area = GetArea(player.transform.position.x);
            if (Area != StationArea.LoadingBay)
                _enteredCorridor = true;

            UpdateCooling();
            Remaining = 0;
            GuidanceTarget = null;
            Goal = GetGoal();
            if (!gameManager.IsPlaying)
                return;

            // 창 이탈로 멈춘 상태에서 송전 완료 프리셋을 적용하면 전력 변경 알림은 이미 끝났다
            if (Goal == StationGoal.Restored)
            {
                CompleteTransmission();
                return;
            }

            Checkpoint.TrySave(GetStage(), _enteredCorridor, Area);

            // 포탑 교전이나 점프가 끝나 저장 가능한 프레임에만 보스를 깨운다
            if (Goal == StationGoal.PrepareGuardian && Checkpoint.HasGuardianCheckpoint)
            {
                _guardian.Wake();
                Goal = GetGuardianGoal();
            }
        }

        // 위치만으로 진행을 건너뛰지 않도록 실제 구역 해금 조건을 따른다
        private StationCheckpoint.Stage GetStage()
        {
            if (Goal == StationGoal.PrepareGuardian)
                return StationCheckpoint.Stage.BeforeGuardian;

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
            if (remaining > 0)
                return $"추적 로봇 {remaining}대 남음";

            return _guardian.Defeated ? null : "관제탑 경비 로봇 작동 중";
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
            if (_console.IsPowered && _guardian.Defeated)
                return StationGoal.Restored;
            if (!gate.HasPassed)
                return GetGateGoal();

            if (Area == StationArea.Lift)
            {
                StationGoal goal = liftRoute.GetGoal(player, liftRoutes, out int count);
                Remaining = count;
                GuidanceTarget = liftRoute.Target;
                return goal;
            }

            Remaining = PatrolRoute.CountRemaining(liftRoutes);
            if (Remaining > 0)
                return Area < StationArea.Lift ? StationGoal.ReachLift : StationGoal.ClearLift;

            Remaining = PatrolRoute.CountRemaining(towerRoutes);
            if (Remaining > 0)
                return Area == StationArea.Tower ? StationGoal.ClearTower : StationGoal.ClimbStairs;

            if (!_guardian.Defeated)
                return GetGuardianGoal();

            if (player.Equipment.Power == 0)
                return StationGoal.RecoverPower;

            return Area == StationArea.Tower ? StationGoal.SupplyConsole : StationGoal.ReachConsole;
        }

        // 전력은 그대로 남지만 실제 냉각 흐름은 덮개가 열려 있는 동안에만 표시한다
        private void UpdateCooling()
        {
            bool active = _guardian.State == TowerGuardian.Phase.Opening
                || _guardian.State == TowerGuardian.Phase.Exposed;
            if (coolingActive.activeSelf != active)
                coolingActive.SetActive(active);
            if (coolingIdle.activeSelf == _guardian.CoolingUnlocked)
                coolingIdle.SetActive(!_guardian.CoolingUnlocked);

            if (_guardian.Health > 0)
                return;

            foreach (GameObject alert in towerAlerts)
            {
                if (alert.activeSelf)
                    alert.SetActive(false);
            }
        }

        private StationGoal GetGuardianGoal()
        {
            if (Area != StationArea.Tower)
                return StationGoal.ClimbStairs;

            if (_guardian.State == TowerGuardian.Phase.Standby)
                return StationGoal.PrepareGuardian;

            Remaining = _guardian.Percent;
            if (_guardian.Health == 0)
                return StationGoal.Shutdown;
            if (!_guardian.CoolingUnlocked)
                return StationGoal.Guard;
            if (_guardian.State == TowerGuardian.Phase.Exposed)
            {
                Remaining = _guardian.SecondsLeft;
                return StationGoal.RearCore;
            }
            if (_guardian.State == TowerGuardian.Phase.Opening)
                return StationGoal.OpeningCore;
            if (coolingCircuit.IsPowered)
                return StationGoal.ResetCooler;

            Remaining = coolingCircuit.Amount;
            return StationGoal.Cool;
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
