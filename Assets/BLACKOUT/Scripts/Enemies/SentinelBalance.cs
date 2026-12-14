using UnityEngine;

namespace Blackout.Enemies
{
    [CreateAssetMenu(menuName = "Blackout/Combat/SentinelBalance")]
    public sealed class SentinelBalance : EnemyBalance
    {
        [SerializeField, Min(0.05f), InspectorName("게이트 예고 시간")] private float gateWarning = 1f;
        [SerializeField, Min(0.05f), InspectorName("방향 고정 시간")] private float gateLock = 0.3f;
        [SerializeField, Min(0.05f), InspectorName("연사 간격")] private float interval = 0.2f;
        [SerializeField, Min(0.05f), InspectorName("방열 시간")] private float cooling = 2f;
        [SerializeField, Min(0.05f), InspectorName("두 포탑의 시작 간격")] private float stagger = 1.15f;

        public float GateWarning => gateWarning;
        public float GateLock => gateLock;
        public float Interval => interval;
        public float Cooling => cooling;
        public float Stagger => stagger;
    }
}
