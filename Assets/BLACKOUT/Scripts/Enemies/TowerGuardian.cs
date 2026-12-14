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

        private const float BodyRadius = 1.05f;
        private const float FacingTolerance = 30f;

        [SerializeField] private GuardianRig rig;
        [SerializeField] private GuardianBalance balance;

        private readonly Collider[] _obstacles = new Collider[12];
        private readonly SurfaceQuery _sight = new SurfaceQuery();
        private Player _player;
        private GameManager _game;
        private FacilityPower _cooler;
        private Vector3 _home;
        private Vector3 _aim;
        private float _elapsed;
        private float _duration;
        private bool _waveUsed;
        private bool _powered;

        private GuardianBalance.Tempo Tempo => balance.GetTempo(Health);

        public Phase State { get; private set; }
        public int Health { get; private set; }
        internal Vector3 PlayerPosition => _player.transform.position;
        public int Percent => Mathf.CeilToInt(100f * Health / balance.MaxHealth);
        public bool Defeated => State == Phase.Dead;
        public bool CoolingUnlocked => Health <= balance.MaxHealth / 2 && State != Phase.Overheat;
        public int SecondsLeft => Mathf.CeilToInt(Mathf.Max(0f, balance.ExposureSeconds - _elapsed));
        private bool VentOpen => State == Phase.Recoil || State == Phase.Recover;
        private Vector3 Target => _player.transform.position + Vector3.up;

        internal void Initialize(GameManager game, Player player, FacilityPower cooler)
        {
            _game = game;
            _player = player;
            _cooler = cooler;
            _home = transform.position;
            Health = balance.MaxHealth;
            _powered = cooler.IsPowered;
            cooler.Changed += OnPowerChanged;
            cooler.SetGuardian(this);
            rig.Initialize(this, balance.WaveRadius);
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
                BeginAdvance();
        }

        private void Update()
        {
            if (_game == null || !_game.IsPlaying || State == Phase.Dead)
                return;

            float delta = Time.deltaTime;
            rig.TickPulse(_player, balance.PulseDamage, delta);
            _elapsed += delta;
            if (State == Phase.Advance)
                Advance(delta);
            if (State == Phase.Aim && _elapsed < balance.AimTime - balance.LockTime)
                _aim = Target;

            if (_duration > 0f && _elapsed >= _duration)
                FinishPhase();

            float progress = _duration > 0f ? Mathf.Clamp01(_elapsed / _duration) : 0f;
            rig.Animate(State, progress, _aim, VentOpen && !CoolingUnlocked);
        }

        // 거리가 멀 때는 전진 시간을 더 주되 경계에서 무한히 걷지 않는다.
        private void BeginAdvance()
        {
            float distance = Vector3.Distance(_player.transform.position, transform.position);
            float duration = distance > balance.WaveRadius ? Tempo.Pursuit : Tempo.Advance;
            Enter(Phase.Advance, duration);
        }

        private void Advance(float delta)
        {
            Vector3 direction = _player.transform.position - transform.position;
            direction.y = 0f;
            rig.Step(0f);
            if (direction.sqrMagnitude < 0.01f)
                return;

            Quaternion facing = Quaternion.LookRotation(direction);
            transform.rotation = Quaternion.RotateTowards(transform.rotation, facing, balance.TurnSpeed * delta);
            float gap = direction.magnitude - balance.StopDistance;
            if (gap <= 0f || Quaternion.Angle(transform.rotation, facing) >= FacingTolerance)
                return;

            float step = Mathf.Min(gap, Tempo.Speed * delta);
            Vector3 next = transform.position + direction.normalized * step;
            next = _home + Vector3.ClampMagnitude(next - _home, balance.TerritoryRadius);
            if (!CanOccupy(next))
                return;

            rig.Step(Vector3.Distance(next, transform.position));
            transform.position = next;
        }

        // 냉각기 양옆의 조작 동선과 보스 뒤로 돌아갈 공간을 남긴다.
        private bool CanOccupy(Vector3 next)
        {
            Vector3 offset = next - _cooler.transform.position;
            offset.y = 0f;
            if (offset.magnitude < balance.CoolerClearance)
                return false;

            Vector3 bottom = next + Vector3.up * (BodyRadius + 0.08f);
            Vector3 top = next + Vector3.up * 2.1f;
            int count = Physics.OverlapCapsuleNonAlloc(bottom, top, BodyRadius, _obstacles,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
                if (!_obstacles[i].transform.IsChildOf(transform))
                    return false;

            return true;
        }

        private bool InWaveRange()
        {
            Vector3 offset = _player.transform.position - transform.position;
            if (Mathf.Abs(offset.y) > 1.8f)
                return false;

            offset.y = 0f;
            return offset.magnitude <= balance.WaveRadius;
        }

        private void FinishPhase()
        {
            switch (State)
            {
                case Phase.Advance:
                    _aim = Target;
                    // 충격파는 근처에 대상이 있을 때만 쓰고 연속 사용하지 않는다.
                    if (!_waveUsed && InWaveRange())
                        Enter(Phase.Raise, balance.WaveWarning);
                    else
                        Enter(Phase.Aim, balance.AimTime);
                    break;
                case Phase.Aim:
                    if (rig.HasPulse)
                        return;

                    rig.Launch(_aim, balance.PulseSpeed);
                    _waveUsed = false;
                    Enter(Phase.Recoil, Tempo.Recoil);
                    break;
                case Phase.Raise:
                    Shockwave();
                    _waveUsed = true;
                    Enter(Phase.Recover, balance.WaveRecovery);
                    break;
                case Phase.Overheat:
                    if (_cooler.IsPowered)
                        Enter(Phase.Opening, 0.55f);
                    else
                        BeginAdvance();
                    break;
                case Phase.Opening:
                    Enter(Phase.Exposed, balance.ExposureSeconds);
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
                    BeginAdvance();
                    break;
            }
        }

        // 준비 동작이 끝날 때 원 안에 남아 있는 경우만 한 번 판정한다. 높이와 엄폐를 존중한다.
        private void Shockwave()
        {
            if (!InWaveRange())
                return;

            Vector3 origin = transform.position + Vector3.up;
            if (_sight.TryFind(transform, origin, Target, out RaycastHit hit))
            {
                if (!hit.transform.IsChildOf(_player.transform))
                    return;
            }
            _player.TryTakeDamage(balance.WaveDamage);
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

            int half = balance.MaxHealth / 2;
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
            int threshold = balance.MaxHealth / 4;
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
