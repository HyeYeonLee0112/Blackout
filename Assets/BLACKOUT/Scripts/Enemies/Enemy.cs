using Blackout.Core;
using Blackout.Interactions;
using Blackout.Players;
using UnityEngine;
using UnityEngine.AI;

namespace Blackout.Enemies
{
    // 이동형은 순찰과 수색을 수행하고 고정형은 연결된 회로가 켜진 동안만 반응한다
    [DisallowMultipleComponent]
    public sealed class Enemy : MonoBehaviour, IDamageable
    {
        public enum Phase { Offline, Patrol, Chase, Search, Warning, Recovery, Dead, DashWarning, Dash }

        [SerializeField] private EnemyView view;
        [SerializeField] private ResidualPower reward;
        [SerializeField] private EnemyBalance balance;

        private int _health;
        private TrackerDash _dash;
        private TrackerLaser _laser;
        private TrackerBalance _tracker;
        private Player _player;
        private GameManager _game;
        private GameObject _power;
        private Transform _mount;
        private GateSentinel _gateUnit;
        internal bool IsGateUnit => _gateUnit != null;
        private NavMeshAgent _agent;
        private TrackerLocomotion _locomotion;
        private PatrolRoute _route;
        private TrackerBoundary _boundary;
        private int _pointIndex = 1;
        private int _direction = 1;
        private Vector3 _lastKnown;
        private float _searchUntil;
        private float _deadline;
        private float _nextPath;

        // 에디터가 플레이 중 스크립트를 다시 불러온 경우에도 이동형만 경계 상태를 준비한다
        private TrackerBoundary Boundary => _boundary ??= new TrackerBoundary(_agent);
        public Phase State { get; private set; }
        public int Health => _health;
        internal int MaxHealth => balance.MaxHealth;
        internal event System.Action<int> Damaged;
        internal bool InCombat => (_gateUnit != null && _gateUnit.HasPulses) || State == Phase.Chase || State == Phase.Search
            || State == Phase.Warning || State == Phase.Recovery || IsDashing;
        private bool IsDashing => State == Phase.DashWarning || State == Phase.Dash;

        // 안전할 때만 저장하므로 진행 중인 공격과 탐색 타이머는 필요하지 않다
        [System.Serializable]
        internal struct Snapshot
        {
            public Vector3 Position;
            public Quaternion Rotation;
            public int Health, Point, Direction;
            public bool HasReward;

            internal Snapshot(Enemy enemy)
            {
                Position = enemy.transform.position;
                Rotation = enemy.transform.rotation;
                Health = enemy._health;
                Point = enemy._pointIndex;
                Direction = enemy._direction;
                HasReward = Health == 0 && enemy.reward.enabled;
            }
        }
        private bool Mobile => _agent != null;
        private bool Powered => Mobile || (_power != null && _power.activeInHierarchy);

        // 이동형만 경로를 요청한다. 고정형은 감지 표시와 회전만 갱신한다
        private void Awake()
        {
            _health = balance.MaxHealth;
            _agent = GetComponent<NavMeshAgent>();
            _locomotion = GetComponent<TrackerLocomotion>();
        }

        // 씬의 플레이어와 게임 상태를 연결하고 이동형은 순찰 경로를, 고정형은 전원과 거치대를 받는다
        internal void Initialize(Player player, GameManager game, GameObject power, Transform mount, PatrolRoute route = null)
        {
            _player = player;
            _game = game;
            _power = power;
            _mount = mount;
            if (mount != null && mount.TryGetComponent(out _gateUnit))
                _gateUnit.Initialize(player, game, view, (SentinelBalance)balance);
            _route = route;
            if (Mobile)
            {
                _tracker = (TrackerBalance)balance;
                _dash = new TrackerDash(_agent, _tracker, player.transform);
                _laser = new TrackerLaser(view, _tracker, player);
                player.Equipment.AttackPerformed += HearNoise;
            }

            SetPhase(Powered ? Phase.Patrol : Phase.Offline);
        }

        // 기존 장비 알림에 죽은 인스턴스가 남지 않도록 해제한다
        private void OnDestroy()
        {
            if (_player != null)
                _player.Equipment.AttackPerformed -= HearNoise;
        }

        // 시야를 잃은 동안에는 마지막으로 감지한 위치만 기억한다
        private void Update()
        {
            if (_game == null || !_game.IsPlaying || State == Phase.Dead)
                return;

            if (!Powered)
            {
                if (State != Phase.Offline)
                    SetPhase(Phase.Offline);
                return;
            }

            if (IsDashing)
            {
                UpdateDash();
                return;
            }

            Vector3 target = _player.transform.position + Vector3.up;
            Vector3 delta = target - view.Origin;
            float distance = delta.magnitude;
            bool visible = distance <= balance.Sight && CanSee(delta, distance);
            if (_gateUnit != null)
            {
                SetPhase(_gateUnit.Tick(State, visible && distance <= balance.Reach, target));
                return;
            }
            if (Mobile && Boundary.WaitingForEntry)
            {
                if (!Boundary.CheckEntry(_player.transform.position))
                {
                    Move(false);
                    return;
                }

                _nextPath = 0f;
            }

            if (visible)
                RememberPlayer();

            // 원거리 공격은 이동 상태와 독립적으로 처리한다. 돌진 거리 안에서는 기존 근접 패턴을 쓴다.
            if (Mobile && distance > _tracker.DashRange)
            {
                bool recovering = State == Phase.Recovery && Time.time < _deadline;
                if (!recovering && State != Phase.Warning)
                {
                    Move(visible);
                    if (State == Phase.Chase)
                        _laser.Tick(target);
                    return;
                }
            }

            _laser?.Cancel();
            if (State == Phase.Warning)
            {
                // 예고 중 엄폐하거나 범위를 벗어나면 이번 행동은 취소한다
                if (!visible || distance > balance.Reach)
                {
                    BeginRecovery();
                    return;
                }

                view.ShowWarning(target);
                if (Time.time >= _deadline)
                {
                    BeginRecovery();
                    _player.TryTakeDamage(balance.Damage);
                }
                return;
            }

            if (State == Phase.Recovery && Time.time < _deadline)
            {
                if (Mobile && visible)
                    FaceDuringRecovery(target);
                return;
            }

            if (visible && distance <= balance.Reach)
            {
                SetPhase(Phase.Warning);
                _deadline = Time.time + balance.WarningSeconds;
                view.ShowWarning(target);
                return;
            }

            bool canDash = Mobile && visible;
            if (canDash && _dash.TryPrepare())
            {
                SetPhase(Phase.DashWarning);
                _deadline = Time.time + _tracker.DashWarning;
                view.ShowWarning(_dash.End + Vector3.up * 0.08f);
                return;
            }

            if (Mobile)
                Move(visible);
            else
                SetPhase(Phase.Patrol);
        }

        private void UpdateDash()
        {
            if (Time.time < _deadline)
                return;
            if (State == Phase.DashWarning)
                SetPhase(Phase.Dash);

            if (!_dash.Step(Time.deltaTime, out bool hitPlayer))
                return;

            if (hitPlayer)
                _player.TryTakeDamage(balance.Damage);

            SetPhase(Phase.Recovery);
            _deadline = Time.time + _tracker.DashRecovery;
            _nextPath = 0f;
        }

        // 0이 된 프레임부터 추가 피해와 보상 생성을 차단한다
        public bool TryTakeDamage(int amount)
        {
            bool unavailable = _health <= 0 || _game == null;
            if (amount <= 0 || unavailable)
                return false;
            bool inactive = !Powered && !IsGateUnit;
            if (!_game.IsPlaying || inactive)
                return false;

            int previousHealth = _health;
            _health = Mathf.Max(0, _health - amount);
            if (_health < previousHealth)
                Damaged?.Invoke(previousHealth);
            if (_health > 0)
            {
                RememberPlayer();
                view.FlashHit();
                return true;
            }

            DisableUnit(false);
            if (!IsGateUnit)
                reward.Activate(_player, Mobile);
            return true;
        }

        // 새로 생성된 적을 저장 위치로 옮긴다. 이미 회수한 잔해는 등록하지 않는다
        internal void Restore(Snapshot saved)
        {
            _health = saved.Health;
            _pointIndex = saved.Point;
            _direction = saved.Direction;
            if (Mobile)
                _agent.Warp(saved.Position);
            transform.SetPositionAndRotation(saved.Position, saved.Rotation);
            if (_health > 0)
            {
                SetPhase(Powered ? Phase.Patrol : Phase.Offline);
                return;
            }

            DisableUnit(true);
            if (saved.HasReward && !IsGateUnit)
                reward.Activate(_player, Mobile);
        }

        // 복원 시 사망 연출은 건너뛰고 잔해의 최종 자세만 적용한다
        private void DisableUnit(bool restoring)
        {
            SetPhase(Phase.Dead);
            // 잔해가 통행과 전력 회수를 막지 않도록 본체의 충돌만 제거한다
            GetComponent<Collider>().enabled = false;
            if (Mobile)
            {
                _player.Equipment.AttackPerformed -= HearNoise;
                _locomotion.Collapse(restoring);
                _agent.enabled = false;
            }
            else if (_gateUnit == null)
                view.PowerDown(_mount, _power, restoring);

            enabled = false;
        }

        // 시야 검사에서 자기 자신의 충돌 영역은 시작점을 내부에 두어 제외한다
        private bool CanSee(Vector3 delta, float distance)
        {
            bool patrolling = Mobile && State == Phase.Patrol;
            bool useFrontView = patrolling && !Boundary.WaitingForEntry && distance > 3f;
            if (useFrontView && Vector3.Dot(transform.forward, delta.normalized) < 0.25f)
                return false;

            return Physics.Raycast(view.Origin, delta, out RaycastHit hit, distance + 0.1f,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)
                && hit.collider.transform.IsChildOf(_player.transform);
        }

        // 장비를 실제로 사용했을 때만 주변 이동형에게 위치를 알린다
        private void HearNoise(AttackKind kind)
        {
            if (_health <= 0 || !_game.IsPlaying)
                return;

            if (Vector3.Distance(transform.position, _player.transform.position) <= balance.Sight)
                RememberPlayer();
        }

        // 시야나 소리가 끊기면 3초 동안 마지막 위치를 조사한다
        private void RememberPlayer()
        {
            if (Mobile && Boundary.WaitingForEntry)
                return;

            _lastKnown = _player.transform.position;
            _searchUntil = Time.time + 3f;
        }

        // 추적과 수색 중에는 순찰 진행 방향과 목표를 보존하고 수색이 끝나면 해당 지점으로 복귀한다
        private void Move(bool visible)
        {
            if (visible)
                SetPhase(Phase.Chase);
            else if (Time.time < _searchUntil)
                SetPhase(Phase.Search);
            else
                SetPhase(Phase.Patrol);

            if (!_agent.isOnNavMesh || Time.time < _nextPath)
                return;

            _nextPath = Time.time + 0.2f;
            Vector3 destination = _lastKnown;
            // 경계에 닿은 프레임에 순찰 경로를 요청해 정지하거나 다시 수색하지 않는다
            if (State != Phase.Patrol && Boundary.ReachedBoundary(_lastKnown, out destination))
            {
                _searchUntil = 0f;
                SetPhase(Phase.Patrol);
            }

            if (State == Phase.Patrol)
                destination = _route.GetDestination(transform.position, ref _pointIndex, ref _direction);

            _agent.isStopped = false;
            _agent.SetDestination(destination);
        }

        // 예고가 끝나거나 취소된 직후에는 곧바로 다시 시작하지 않는다
        // 후딜 동안 발은 제자리에 두고 시야 안의 플레이어만 천천히 따라본다.
        private void FaceDuringRecovery(Vector3 target)
        {
            Vector3 direction = Vector3.ProjectOnPlane(target - transform.position, Vector3.up);
            if (direction.sqrMagnitude > 0.001f)
                transform.rotation = Quaternion.RotateTowards(transform.rotation,
                    Quaternion.LookRotation(direction), 120f * Time.deltaTime);
        }

        private void BeginRecovery()
        {
            SetPhase(Phase.Recovery);
            _deadline = Time.time + balance.RecoverySeconds;
        }

        // 예고를 벗어나면 선을 지우고 예고와 대기 중에는 추적 이동을 멈춘다
        private void SetPhase(Phase phase)
        {
            if (State == phase && phase != Phase.Offline)
                return;

            if (Mobile && phase == Phase.Recovery)
                _locomotion.BeginRecovery(IsDashing ? _tracker.DashRecovery : balance.RecoverySeconds);

            if (phase != Phase.Chase)
                _laser?.Cancel();

            State = phase;
            if (Mobile)
                _agent.speed = phase == Phase.Chase ? _tracker.ChaseSpeed : _tracker.PatrolSpeed;

            bool stopMovement = IsDashing || phase == Phase.Warning || phase == Phase.Dead;
            if (Mobile && stopMovement && _agent.isOnNavMesh)
                _agent.isStopped = true;

            view.SetPhase(phase);
            if (_gateUnit != null)
                _gateUnit.ApplyPhase(phase);
        }
    }
}
