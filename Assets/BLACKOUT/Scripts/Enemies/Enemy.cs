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
        public enum Phase { Offline, Patrol, Chase, Search, Warning, Recovery, Dead }

        private const float DropOffset = 0.85f;

        [SerializeField] private EnemyView view;
        [SerializeField] private ResidualPower reward;
        [SerializeField, Min(1)] private int health = 30;
        [SerializeField, Min(1)] private int damage = 15;
        // 거리는 월드 단위이며 예고와 행동 간격은 게임 시간 기준 초다
        [SerializeField, Min(1f)] private float sight = 14f;
        [SerializeField, Min(1f)] private float reach = 2.4f;
        [SerializeField, Min(0.1f)] private float warningSeconds = 0.6f;
        [SerializeField, Min(0.1f)] private float recoverySeconds = 1.4f;

        private Player _player;
        private GameManager _game;
        private GameObject _power;
        private Transform _mount;
        private NavMeshAgent _agent;
        private TrackerLocomotion _locomotion;
        private PatrolRoute _route;
        private int _pointIndex = 1;
        private int _direction = 1;
        private Vector3 _lastKnown;
        private float _searchUntil;
        private float _deadline;
        private float _nextPath;

        public Phase State { get; private set; }
        public int Health => health;
        private bool Mobile => _agent != null;
        private bool Powered => Mobile || (_power != null && _power.activeInHierarchy);

        // 이동형만 경로를 요청한다. 고정형은 감지 표시와 회전만 갱신한다
        private void Awake()
        {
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
            _route = route;
            if (Mobile)
                player.Equipment.AttackPerformed += HearNoise;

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

            Vector3 target = _player.transform.position + Vector3.up;
            Vector3 delta = target - view.Origin;
            float distance = delta.magnitude;
            bool visible = distance <= sight && CanSee(delta, distance);
            if (visible)
                RememberPlayer();

            if (State == Phase.Warning)
            {
                // 예고 중 엄폐하거나 범위를 벗어나면 이번 행동은 취소한다
                if (!visible || distance > reach)
                {
                    BeginRecovery();
                    return;
                }

                view.ShowWarning(target);
                if (Time.time >= _deadline)
                {
                    BeginRecovery();
                    _player.TryTakeDamage(damage);
                }
                return;
            }

            if (State == Phase.Recovery && Time.time < _deadline)
                return;

            if (visible && distance <= reach)
            {
                SetPhase(Phase.Warning);
                _deadline = Time.time + warningSeconds;
                view.ShowWarning(target);
                return;
            }

            if (Mobile)
                Move(visible);
            else
                SetPhase(Phase.Patrol);
        }

        // 0이 된 프레임부터 추가 피해와 보상 생성을 차단한다
        public bool TryTakeDamage(int amount)
        {
            if (amount <= 0 || health <= 0 || _game == null || !_game.IsPlaying || !Powered)
                return false;

            health = Mathf.Max(0, health - amount);
            if (health > 0)
            {
                RememberPlayer();
                view.FlashHit();
                return true;
            }

            SetPhase(Phase.Dead);
            // 잔해가 통행과 전력 회수를 막지 않도록 본체의 충돌만 제거한다
            GetComponent<Collider>().enabled = false;
            if (Mobile)
            {
                _player.Equipment.AttackPerformed -= HearNoise;
                _locomotion.Collapse();
                _agent.enabled = false;
            }
            else
            {
                view.PowerDown(_mount, _power);
            }

            // 적 오브젝트는 씬이 끝날 때까지 남는다. 체력이 0이므로 보상은 한 번만 생성한다
            enabled = false;
            DropPower();
            return true;
        }

        // 시야 검사에서 자기 자신의 충돌 영역은 시작점을 내부에 두어 제외한다
        private bool CanSee(Vector3 delta, float distance)
        {
            bool useFrontView = Mobile && State == Phase.Patrol && distance > 3f;
            if (useFrontView && Vector3.Dot(transform.forward, delta.normalized) < 0.25f)
                return false;

            return Physics.Raycast(view.Origin, delta, out RaycastHit hit, distance + 0.1f,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)
                && hit.collider.transform.IsChildOf(_player.transform);
        }

        // 장비를 실제로 사용했을 때만 주변 이동형에게 위치를 알린다
        private void HearNoise(AttackKind kind)
        {
            if (health <= 0 || !_game.IsPlaying)
                return;

            if (Vector3.Distance(transform.position, _player.transform.position) <= sight)
                RememberPlayer();
        }

        // 시야나 소리가 끊기면 3초 동안 마지막 위치를 조사한다
        private void RememberPlayer()
        {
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
            if (State == Phase.Patrol)
                destination = _route.GetDestination(transform.position, ref _pointIndex, ref _direction);

            _agent.isStopped = false;
            _agent.SetDestination(destination);
        }

        // 예고가 끝나거나 취소된 직후에는 곧바로 다시 시작하지 않는다
        private void BeginRecovery()
        {
            SetPhase(Phase.Recovery);
            _deadline = Time.time + recoverySeconds;
        }

        // 예고를 벗어나면 선을 지우고 예고와 대기 중에는 추적 이동을 멈춘다
        private void SetPhase(Phase phase)
        {
            if (State == phase && phase != Phase.Offline)
                return;

            State = phase;
            if (Mobile)
                _locomotion.SetChasing(phase == Phase.Chase);

            bool stopMovement = phase == Phase.Warning || phase == Phase.Dead;
            if (Mobile && stopMovement && _agent.isOnNavMesh)
                _agent.isStopped = true;

            view.SetPhase(phase);
        }

        // 보상의 폭만큼 여유가 있고 바로 아래에 바닥이 있는 경우에만 옆으로 옮긴다
        private static bool CanDropBeside(Vector3 origin, Vector3 side)
        {
            if (Physics.SphereCast(origin, 0.25f, side, out _, DropOffset,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                return false;

            return Physics.Raycast(origin + side * DropOffset, Vector3.down, 0.8f,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
        }

        // 높은 곳의 고정형도 플레이어가 회수할 수 있도록 지면에 전력을 남긴다
        private void DropPower()
        {
            Vector3 point = transform.position + Vector3.up * 0.5f;
            // 쓰러지는 방향과 겹치지 않는 옆 공간을 우선하고 양쪽이 막혔으면 원래 위치를 쓴다
            if (Mobile)
            {
                if (CanDropBeside(point, transform.right))
                    point += transform.right * DropOffset;
                else if (CanDropBeside(point, -transform.right))
                    point -= transform.right * DropOffset;
            }

            if (Physics.Raycast(point, Vector3.down, out RaycastHit floor, 12f,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                point = floor.point + Vector3.up * 0.38f;

            Instantiate(reward, point, Quaternion.identity).Initialize(_player.Equipment);
        }
    }
}
