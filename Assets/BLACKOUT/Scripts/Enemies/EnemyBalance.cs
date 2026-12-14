using UnityEngine;

namespace Blackout.Enemies
{
    public abstract class EnemyBalance : ScriptableObject
    {
        [SerializeField, Min(1), InspectorName("최대 체력")] private int maxHealth = 30;
        [SerializeField, Min(1), InspectorName("피해량")] private int damage = 15;
        [SerializeField, Min(0.05f), InspectorName("감지 거리")] private float sight = 14f;
        [SerializeField, Min(0.05f), InspectorName("기본 공격 거리")] private float reach = 2.4f;
        [SerializeField, Min(0.05f), InspectorName("기본 공격 예고 시간")] private float warningSeconds = 0.6f;
        [SerializeField, Min(0.05f), InspectorName("공격 후 대기 시간")] private float recoverySeconds = 1.4f;

        public int MaxHealth => maxHealth;
        public int Damage => damage;
        public float Sight => sight;
        public float Reach => reach;
        public float WarningSeconds => warningSeconds;
        public float RecoverySeconds => recoverySeconds;
    }
}
