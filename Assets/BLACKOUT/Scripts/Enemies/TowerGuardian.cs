using Blackout.Core;
using Blackout.Interactions;
using Blackout.Players;
using UnityEngine;

namespace Blackout.Enemies
{
    // 관제탑 경비 로봇은 공격 순서와 냉각 전환을 하나의 게임 시간으로 관리한다
    [DisallowMultipleComponent]
    public sealed class TowerGuardian : MonoBehaviour, IDamageable
    {
        public enum Phase
        {
            Standby, Advance, Aim, Recoil, Raise, Recover, Overheat, Opening, Exposed, Closing, Restart, Collapse, Dead
        }

        private const float AimSeconds = 1.2f;
        private const float LockSeconds = 0.35f;
        private const float ExposureSeconds = 8f;
        internal const float Arc = 70f;
        internal const float Radius = 7f;

        [SerializeField] private GuardianRig rig;
        [SerializeField, Min(4)] private int maxHealth = 120;
        [SerializeField, Min(1)] private int pulseDamage = 16;
        [SerializeField, Min(1)] private int impactDamage = 24;
        [SerializeField, Min(0.1f)] private float speed = 1.8f;

        private readonly SurfaceQuery _sight = new SurfaceQuery();
        private Player _player;
        private GameManager _game;
        private FacilityPower _cooler;
        private Vector3 _home;
        private Vector3 _aim;
        private float _elapsed;
        private float _duration;
        private bool _slamNext;
        private bool _powered;

        public Phase State { get; private set; }
        public int Health { get; private set; }
        internal Vector3 PlayerPosition => _player.transform.position;
        public int Percent => Mathf.CeilToInt(100f * Health / maxHealth);
        public bool Defeated => State == Phase.Dead;
        public bool CoolingUnlocked => Health <= maxHealth / 2 && State != Phase.Overheat;
        public int SecondsLeft => Mathf.CeilToInt(Mathf.Max(0f, ExposureSeconds - _elapsed));
        private bool VentOpen => State == Phase.Recoil || State == Phase.Recover;
        private Vector3 Target => _player.transform.position + Vector3.up;

        internal void Initialize(GameManager game, Player player, FacilityPower cooler)
        {
            _game = game;
            _player = player;
            _cooler = cooler;
            _home = transform.position;
            Health = maxHealth;
            _powered = cooler.IsPowered;
            cooler.Changed += OnPowerChanged;
            cooler.SetGuardian(this);
            rig.Initialize(this);
            Enter(Phase.Standby, 0f);
        }

        private void OnDestroy()
        {
            if (_cooler != null)
                _cooler.Changed -= OnPowerChanged;
        }

        internal void Wake()
        {
            if (State == Phase.Standby)
                Enter(Phase.Advance, 1.5f);
        }

        private void Update()
        {
            if (_game == null || !_game.IsPlaying || State == Phase.Dead)
                return;

            float delta = Time.deltaTime;
            rig.TickPulse(_player, pulseDamage, delta);
            _elapsed += delta;
            if (State == Phase.Advance)
                Advance(delta);
            if (State == Phase.Aim && _elapsed < AimSeconds - LockSeconds)
                _aim = Target;

            if (_duration > 0f && _elapsed >= _duration)
                FinishPhase();

            float progress = _duration > 0f ? Mathf.Clamp01(_elapsed / _duration) : 0f;
            rig.Animate(State, progress, _aim, VentOpen && !CoolingUnlocked);
        }

        // 관제탑 중앙 설비와 뒤쪽 송전석 사이의 빈 작업 구역 안에서만 전진한다
        private void Advance(float delta)
        {
            Vector3 direction = _player.transform.position - transform.position;
            direction.y = 0f;
            if (direction.sqrMagnitude < 0.01f)
                return;

            Quaternion facing = Quaternion.LookRotation(direction);
            transform.rotation = Quaternion.RotateTowards(transform.rotation, facing, 150f * delta);
            Vector3 next = transform.position;
            if (direction.magnitude > 4f && Quaternion.Angle(transform.rotation, facing) < 30f)
            {
                next += transform.forward * (speed * delta);
                next = _home + Vector3.ClampMagnitude(next - _home, 3.5f);
            }
            rig.Step(Vector3.Distance(next, transform.position));
            transform.position = next;
        }

        private void FinishPhase()
        {
            switch (State)
            {
                case Phase.Advance:
                    _aim = Target;
                    if (_slamNext)
                        Enter(Phase.Raise, 1.5f);
                    else
                        Enter(Phase.Aim, AimSeconds);
                    break;
                case Phase.Aim:
                    rig.Launch(_aim);
                    _slamNext = true;
                    Enter(Phase.Recoil, 1.6f);
                    break;
                case Phase.Raise:
                    Impact();
                    _slamNext = false;
                    Enter(Phase.Recover, 2f);
                    break;
                case Phase.Overheat:
                    if (_cooler.IsPowered)
                        Enter(Phase.Opening, 0.55f);
                    else
                        Enter(Phase.Advance, 1.5f);
                    break;
                case Phase.Opening:
                    Enter(Phase.Exposed, ExposureSeconds);
                    break;
                case Phase.Exposed:
                    Enter(Phase.Closing, 0.5f);
                    break;
                case Phase.Closing:
                    Enter(Phase.Restart, 1f);
                    break;
                case Phase.Collapse:
                    Enter(Phase.Dead, 0f);
                    break;
                default:
                    Enter(Phase.Advance, 1.5f);
                    break;
            }
        }

        // 예고한 부채꼴 안에서 바닥 높이가 맞고 엄폐물이 없는 플레이어만 한 번 판정한다
        private void Impact()
        {
            Vector3 offset = Target - (transform.position + Vector3.up);
            if (Mathf.Abs(offset.y) > 1.8f)
                return;
            offset.y = 0f;
            if (offset.magnitude > Radius || Vector3.Angle(transform.forward, offset) > Arc * 0.5f)
                return;

            Vector3 origin = transform.position + Vector3.up;
            if (_sight.TryFind(transform, origin, Target, out RaycastHit hit))
            {
                if (!hit.transform.IsChildOf(_player.transform))
                    return;
            }
            _player.TryTakeDamage(impactDamage);
        }

        // 냉각 전력은 소모하지 않는다. 만료 후에는 회수했다 다시 채워야 열린다
        private void OnPowerChanged()
        {
            bool powered = _cooler.IsPowered;
            if (_powered == powered)
                return;
            _powered = powered;
            if (!CoolingUnlocked || Health == 0)
                return;

            if (powered)
                Enter(Phase.Opening, 0.55f);
            else if (State == Phase.Exposed || State == Phase.Opening)
                Enter(Phase.Closing, 0.5f);
        }

        public bool TryTakeDamage(int amount) => Hit(amount, false);

        // 몸체와 후면의 충돌 영역은 분리하되 체력과 전환은 여기에서만 확정한다
        internal bool Hit(int amount, bool rear)
        {
            if (_game == null || !_game.IsPlaying)
                return false;
            if (State == Phase.Standby || Health == 0)
                return false;
            if (amount <= 0)
                return false;

            int half = maxHealth / 2;
            if (Health > half)
            {
                int damage = rear && VentOpen ? amount : Mathf.Max(1, amount / 2);
                Health = Mathf.Max(half, Health - damage);
                if (Health == half)
                    Enter(Phase.Overheat, 2f);
            }
            else
            {
                if (!rear || State != Phase.Exposed)
                {
                    rig.Flash(false);
                    return false;
                }
                DamageCore(amount);
            }

            rig.Flash(true);
            return true;
        }

        // 첫 구간의 초과 피해를 버리고 덮개를 닫는다. 중간에 전력을 뽑아도 구간은 건너뛰지 않는다
        private void DamageCore(int amount)
        {
            int threshold = maxHealth / 4;
            if (Health > threshold)
            {
                Health = Mathf.Max(threshold, Health - amount);
                if (Health == threshold)
                    Enter(Phase.Closing, 0.5f);
                return;
            }

            Health = Mathf.Max(0, Health - amount);
            if (Health == 0)
                Enter(Phase.Collapse, 1.5f);
        }

        private void Enter(Phase state, float duration)
        {
            State = state;
            _elapsed = 0f;
            _duration = duration;
            rig.Begin(state, _cooler.transform.position);
        }
    }
}
