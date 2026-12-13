#if UNITY_EDITOR
using Blackout.Core;
using UnityEngine;

namespace Blackout.Debugging
{
    // 체력과 피해 적용 횟수를 확인하는 에디터 전용 테스트 대상
    [DisallowMultipleComponent]
    public sealed class TestDamageTarget : MonoBehaviour, IDamageable
    {
        [SerializeField, Min(0)] private int health = 100;

        public int Health => health;
        public int HitCount { get; private set; }

        // 활성 상태에서 양수 피해만 반영하고 체력이 감소한 횟수를 기록한다
        public bool TryTakeDamage(int amount)
        {
            if (!isActiveAndEnabled || health <= 0 || amount <= 0)
                return false;

            health = Mathf.Max(0, health - amount);
            HitCount++;
            return true;
        }
    }
}
#endif
