using Blackout.Core;
using UnityEngine;

namespace Blackout.Enemies
{
    // 방열판과 내부 코어의 활성 시점은 각 덮개 동작과 함께 바뀐다
    public sealed class GuardianWeakPoint : MonoBehaviour, IDamageable
    {
        private TowerGuardian _owner;
        private Collider _area;

        internal void Bind(TowerGuardian owner)
        {
            _owner = owner;
            _area = GetComponent<Collider>();
            SetOpen(false);
        }

        internal void SetOpen(bool open) => _area.enabled = open;

        public bool TryTakeDamage(int amount)
        {
            if (!_area.enabled)
                return false;

            Vector3 toPlayer = _owner.PlayerPosition - transform.position;
            return Vector3.Dot(transform.forward, toPlayer) < 0f && _owner.Hit(amount, true);
        }
    }
}
