using Blackout.Players;
using UnityEngine;
using Phase = Blackout.Enemies.TowerGuardian.Phase;

namespace Blackout.Enemies
{
    // 기계 관절은 시간에 따라 절대 자세를 계산해 상태가 중단돼도 변형이 누적되지 않는다
    public sealed class GuardianRig : MonoBehaviour
    {
        [SerializeField] private Transform chassis;
        [SerializeField] private GuardianMotion motion;
        [SerializeField] private Transform emitter;
        [SerializeField] private Transform[] doors;
        [SerializeField] private GuardianWeakPoint[] vents;
        [SerializeField] private GuardianWeakPoint core;
        [SerializeField] private Renderer[] lamps;
        [SerializeField] private Renderer coreLight;
        [SerializeField] private Material amber;
        [SerializeField] private Material danger;
        [SerializeField] private Material cold;
        [SerializeField] private Material off;
        [SerializeField] private Material flash;
        [SerializeField] private LineRenderer sight;
        [SerializeField] private LineRenderer sector;
        [SerializeField] private LineRenderer coolant;
        [SerializeField] private Transform pulse;
        [SerializeField] private Material plasmaMaterial;
        [SerializeField] private Collider[] hull;

        private bool _moving;
        private float _door;
        private float _flashUntil;
        private bool _damaged;
        private GuardianPlasmaEffect _plasma;
        private Vector3 _velocity;
        private float _flight;
        private Vector3 _cooler;
        private Material _lastLight;

        internal void Initialize(TowerGuardian owner, float waveRadius)
        {
            foreach (GuardianWeakPoint vent in vents)
                vent.Bind(owner);
            core.Bind(owner);
            // 이미 발사된 탄은 본체가 이동하거나 회전하더라도 방향을 유지한다
            pulse.SetParent(transform.parent, true);
            pulse.gameObject.SetActive(false);
            if (plasmaMaterial != null)
                _plasma = new GuardianPlasmaEffect(pulse, plasmaMaterial);
            motion.Initialize(chassis);

            // 예고 원을 바닥에 닫힌 선으로 그린다. 기존 전방 부채꼴의 중심선은 사용하지 않는다.
            const int segments = 72;
            sector.loop = true;
            sector.positionCount = segments;
            Vector3 floor = Vector3.up * 0.085f;
            for (int i = 0; i < segments; i++)
            {
                float angle = 360f * i / segments;
                Vector3 point = Quaternion.Euler(0f, angle, 0f) * Vector3.forward;
                sector.SetPosition(i, floor + point * waveRadius);
            }
        }

        internal void Begin(Phase state, Vector3 cooler)
        {
            _cooler = cooler;
            sight.enabled = state == Phase.Aim;
            sector.enabled = state == Phase.Raise;
            coolant.enabled = state == Phase.Opening || state == Phase.Exposed;
            core.SetOpen(state == Phase.Exposed);
            foreach (GuardianWeakPoint vent in vents)
                vent.SetOpen(false);

            // 냉각으로 공격이 중단된 뒤에는 이전 펄스가 약점 공략을 방해하지 않는다.
            if (state == Phase.Opening)
                pulse.gameObject.SetActive(false);

            if (state != Phase.Collapse)
                return;

            pulse.gameObject.SetActive(false);
            foreach (Collider part in hull)
                part.enabled = false;
        }

        internal void Flash(bool damaged)
        {
            _damaged = damaged;
            _flashUntil = Time.time + 0.14f;
        }

        internal void Step(float distance)
        {
            _moving = distance > 0.0001f;
            motion.Step(distance);
        }

        internal void Animate(Phase state, float t, Vector3 aim, bool venting)
        {
            bool dead = state == Phase.Collapse || state == Phase.Dead;
            float hit = _damaged ? Mathf.Clamp01((_flashUntil - Time.time) / 0.14f) : 0f;
            motion.Pose(state, t, _moving, hit);

            foreach (GuardianWeakPoint vent in vents)
            {
                vent.SetOpen(venting);
                float extension = venting ? 1f : 0f;
                float scale = Mathf.MoveTowards(vent.transform.localScale.y, extension, 5f * Time.deltaTime);
                vent.transform.localScale = new Vector3(1f, Mathf.Max(0.01f, scale), 1f);
            }
            float opening = coolant.enabled ? 1f : 0f;
            _door = Mathf.MoveTowards(_door, opening, Time.deltaTime * 2f);
            float slide = Mathf.SmoothStep(0f, 0.38f, _door);
            doors[0].localPosition = Vector3.left * slide;
            doors[1].localPosition = Vector3.right * slide;
            UpdateSignals(state, t, aim, dead);
        }

        private void UpdateSignals(Phase state, float t, Vector3 aim, bool dead)
        {
            if (sight.enabled)
            {
                sight.SetPosition(0, Origin);
                sight.SetPosition(1, aim);
            }
            if (coolant.enabled)
            {
                coolant.SetPosition(0, _cooler + Vector3.up * 1.5f);
                coolant.SetPosition(1, core.transform.position);
            }

            bool warning = sight.enabled || sector.enabled || state == Phase.Overheat;
            Material signal = warning ? danger : amber;
            if (coolant.enabled)
                signal = state == Phase.Exposed && t >= 0.875f ? danger : cold;
            if (Time.time < _flashUntil)
                signal = _damaged ? flash : cold;
            if (dead || state == Phase.Standby)
                signal = off;

            if (signal != _lastLight)
            {
                foreach (Renderer lamp in lamps)
                    lamp.sharedMaterial = signal;
                _lastLight = signal;
            }
            coreLight.sharedMaterial = coolant.enabled ? cold : off;
        }

        private Vector3 Origin => emitter.position;

        // 탄은 한 번 정한 방향으로만 날아가며 다음 공격 전에 수명이 끝난다
        internal bool HasPulse => pulse.gameObject.activeSelf;

        internal void Launch(Vector3 aim, float speed)
        {
            pulse.position = Origin;
            _velocity = (aim - pulse.position).normalized * speed;
            _flight = 4f;
            pulse.gameObject.SetActive(true);
            _plasma?.Play();
        }

        internal void TickPulse(Player player, int damage, float delta)
        {
            if (!pulse.gameObject.activeSelf)
                return;

            Vector3 motion = _velocity * delta;
            _flight -= delta;
            if (Physics.SphereCast(pulse.position, 0.21f, _velocity.normalized, out RaycastHit hit,
                motion.magnitude, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
            {
                if (hit.collider.transform.IsChildOf(player.transform))
                    player.TryTakeDamage(damage);
                pulse.gameObject.SetActive(false);
                return;
            }

            pulse.position += motion;
            if (_flight <= 0f)
                pulse.gameObject.SetActive(false);
        }
    }
}
