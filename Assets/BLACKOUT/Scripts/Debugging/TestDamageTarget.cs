#if UNITY_EDITOR
using Blackout.Core;
using UnityEngine;

namespace Blackout.Debugging
{
    // 체력과 피해 적용 횟수를 확인하는 에디터 전용 테스트 대상
    [DisallowMultipleComponent]
    public sealed class TestDamageTarget : MonoBehaviour, IDamageable
    {
        // Inspector에서 시작 체력을 낮추면 남은 체력보다 큰 피해를 받는 경우도 확인할 수 있다
        [SerializeField, Min(0)] private int health = 100;

        public int Health => health;
        // 한 대상에 충돌 영역이 여러 개여도 한 번의 명중에 이 값이 한 번만 증가해야 한다
        public int HitCount { get; private set; }

        // 활성 상태에서 양수 피해만 반영하고 체력이 감소한 횟수를 기록한다
        public bool TryTakeDamage(int amount)
        {
            if (!isActiveAndEnabled || health <= 0 || amount <= 0)
                return false;

            // 남은 체력보다 큰 피해를 받아도 체력은 0에서 멈춘다
            health = Mathf.Max(0, health - amount);
            HitCount++;
            return true;
        }
    }
}
#endif
