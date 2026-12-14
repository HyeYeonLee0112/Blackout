using UnityEngine;
using UnityEngine.AI;

namespace Blackout.Enemies
{
    // 예고 시작 시 목적지를 고정한다. 도중에 플레이어가 옆으로 빠져도 방향을 바꾸지 않는다.
    internal sealed class TrackerDash
    {
        private const float Skin = 0.04f;
        private readonly NavMeshAgent _agent;
        private readonly TrackerBalance _settings;
        private readonly Transform _player;
        private readonly RaycastHit[] _contacts = new RaycastHit[16];
        private Vector3 _direction;
        private float _remaining;
        private float _readyAt;

        internal Vector3 End => _agent.transform.position + _direction * _remaining;

        internal TrackerDash(NavMeshAgent agent, TrackerBalance settings, Transform player)
        {
            _agent = agent;
            _settings = settings;
            _player = player;
        }

        internal bool TryPrepare()
        {
            if (Time.time < _readyAt || !_agent.isOnNavMesh)
                return false;

            Vector3 delta = _player.position - _agent.transform.position;
            delta.y = 0f;
            if (delta.magnitude > _settings.DashRange || delta.magnitude <= _settings.Reach)
                return false;

            _direction = delta.normalized;
            _remaining = Mathf.Min(delta.magnitude, _settings.DashDistance);
            if (_agent.Raycast(End, out NavMeshHit edge))
                _remaining = Mathf.Min(_remaining, edge.distance - Skin);

            if (_remaining <= _settings.Reach)
                return false;

            _agent.transform.rotation = Quaternion.LookRotation(_direction);
            _readyAt = Time.time + _settings.DashCooldown;
            return true;
        }

        // 이동 가능한 바닥과 실제 충돌체를 함께 검사한다. 한 번 닿으면 즉시 돌진이 끝난다.
        internal bool Step(float delta, out bool hitPlayer)
        {
            hitPlayer = false;
            if (!_agent.isOnNavMesh)
                return true;

            Transform owner = _agent.transform;
            float distance = Mathf.Min(_remaining, _settings.DashSpeed * delta);
            float radius = _agent.radius;
            Vector3 bottom = owner.position + Vector3.up * (radius + Skin);
            Vector3 top = owner.position + Vector3.up * (_agent.height - radius);
            int count = Physics.CapsuleCastNonAlloc(bottom, top, radius, _direction, _contacts,
                distance + Skin, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);

            float nearest = distance + Skin;
            Transform blocker = null;
            for (int i = 0; i < count; i++)
            {
                RaycastHit hit = _contacts[i];
                if (hit.distance > nearest || hit.transform.IsChildOf(owner))
                    continue;

                nearest = hit.distance;
                blocker = hit.transform;
            }

            float step = Mathf.Max(0f, nearest - Skin);
            _agent.Move(_direction * step);
            _remaining -= step;
            if (blocker == null)
                return _remaining <= 0.001f;

            hitPlayer = blocker.IsChildOf(_player);
            return true;
        }
    }
}