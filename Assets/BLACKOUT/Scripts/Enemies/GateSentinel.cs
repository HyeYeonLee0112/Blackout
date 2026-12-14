using Blackout.Core;
using Blackout.Players;
using UnityEngine;
using Phase = Blackout.Enemies.Enemy.Phase;

namespace Blackout.Enemies
{
    // 게이트 한 쌍은 예고 시작 시점만 공유한다. 각자의 시야와 방열은 독립적으로 유지한다.
    public sealed class GateSentinel : MonoBehaviour
    {
        [SerializeField] private Transform housing;
        [SerializeField] private Transform vent;
        [SerializeField] private GameObject pulse;
        [SerializeField] private AudioSource tone;

        private readonly GatePulse[] _pulses = new GatePulse[3];
        private EnemyView _view;
        private SentinelBalance _balance;
        private GateSentinel _partner;
        private float _lastStart = float.NegativeInfinity;
        private float _next;
        private int _fired;
        private Vector3 _aim;
        internal bool HasPulses => System.Array.Exists(_pulses, p => p.InFlight);

        internal void PairWith(GateSentinel partner)
        {
            _partner = partner;
            partner._partner = this;
        }

        internal void Initialize(Player player, GameManager game, EnemyView view, SentinelBalance balance)
        {
            _balance = balance;
            _view = view;
            view.AttachGateLight(housing);
            for (int i = 0; i < _pulses.Length; i++)
            {
                GameObject visual = Instantiate(pulse, transform);
                _pulses[i] = visual.GetComponent<GatePulse>();
                _pulses[i].Initialize(player, game, balance.Damage);
            }
        }

        internal Phase Tick(Phase state, bool visible, Vector3 target)
        {
            if (state == Phase.Recovery && Time.time < _next)
            {
                float open = Mathf.Clamp01((_balance.Cooling - (_next - Time.time)) / 0.18f);
                vent.localRotation = Quaternion.Euler(-30f * open, 0f, 0f);
                return state;
            }

            if (state != Phase.Warning)
            {
                if (!visible)
                {
                    housing.localRotation = Quaternion.Euler(8f, 18f * Mathf.Sin(Time.time), 0f);
                    return Phase.Patrol;
                }

                // 먼저 발견한 쪽이 시작하고 반대편은 잠시 기다린다. 한쪽만 남으면 기다릴 필요가 없다.
                if (_partner != null && Time.time < _partner._lastStart + _balance.Stagger)
                    return Phase.Patrol;

                _lastStart = Time.time;
                _fired = 0;
                _next = Time.time + _balance.GateWarning;
                Track(target);
                tone.Play();
                return Phase.Warning;
            }

            // 표적을 놓치면 이미 출발한 펄스만 남기고 나머지를 취소한다
            if (!visible)
                return _fired == 0 ? Phase.Patrol : Cool();

            if (_fired == 0 && Time.time < _next - _balance.GateLock)
                Track(target);
            if (Time.time < _next)
                return state;

            _view.HideWarning();
            _pulses[_fired].Launch(transform.position, _aim);
            _fired++;
            _next = Time.time + _balance.Interval;
            return _fired == _pulses.Length ? Cool() : Phase.Warning;
        }

        private void Track(Vector3 target)
        {
            _aim = (target - transform.position).normalized;
            housing.rotation = Quaternion.LookRotation(_aim);
            _view.ShowWarning(target);
        }

        private Phase Cool()
        {
            _next = Time.time + _balance.Cooling;
            return Phase.Recovery;
        }

        internal void ApplyPhase(Phase phase)
        {
            if (phase != Phase.Warning)
                tone.Stop();
            vent.localRotation = Quaternion.identity;
            vent.gameObject.SetActive(phase == Phase.Recovery);
            if (phase == Phase.Offline || phase == Phase.Dead)
            {
                _lastStart = float.NegativeInfinity;
                housing.localRotation = Quaternion.Euler(phase == Phase.Dead ? 48f : 10f, 0f, 0f);
            }
        }
    }
}
