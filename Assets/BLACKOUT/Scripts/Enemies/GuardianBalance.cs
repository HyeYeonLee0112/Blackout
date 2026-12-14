using UnityEngine;

namespace Blackout.Enemies
{
    [CreateAssetMenu(menuName = "Blackout/Combat/GuardianBalance")]
    public sealed class GuardianBalance : ScriptableObject
    {
        [System.Serializable]
        public struct Tempo
        {
            [SerializeField, Min(0.05f), InspectorName("전진 속도")] private float speed;
            [SerializeField, Min(0.05f), InspectorName("기본 전진 시간")] private float advance;
            [SerializeField, Min(0.05f), InspectorName("먼 대상 전진 시간")] private float pursuit;
            [SerializeField, Min(0.05f), InspectorName("직선 공격 후 대기 시간")] private float recoil;

            public float Speed => speed;
            public float Advance => advance;
            public float Pursuit => pursuit;
            public float Recoil => recoil;
        }

        [SerializeField, Min(4), InspectorName("최대 체력")] private int maxHealth = 120;
        [SerializeField, Min(1), InspectorName("직선 공격 피해")] private int pulseDamage = 16;
        [SerializeField, Min(0.05f), InspectorName("직선 공격 투사체 속도")] private float pulseSpeed = 10f;
        [SerializeField, Min(1), InspectorName("충격파 피해")] private int waveDamage = 24;
        [SerializeField, Min(0.05f), InspectorName("활동 반경")] private float territoryRadius = 5f;
        [SerializeField, Min(0.05f), InspectorName("냉각기 중심과 최소 거리")] private float coolerClearance = 4f;
        [SerializeField, Min(0.05f), InspectorName("접근 정지 거리")] private float stopDistance = 2.9f;
        [SerializeField, Min(0.05f), InspectorName("초당 회전 각도")] private float turnSpeed = 175f;
        [SerializeField, Min(0.05f), InspectorName("충격파 반경")] private float waveRadius = 4.5f;
        [SerializeField, Min(0.05f), InspectorName("충격파 예고 시간")] private float waveWarning = 1.35f;
        [SerializeField, Min(0.05f), InspectorName("충격파 후 정지 시간")] private float waveRecovery = 1.55f;
        [SerializeField, Min(0.05f), InspectorName("직선 공격 예고 시간")] private float aimTime = 1.15f;
        [SerializeField, Min(0.05f), InspectorName("방향 고정 시간")] private float lockTime = 0.35f;
        [SerializeField, Min(0.05f), InspectorName("코어 노출 시간")] private float exposureSeconds = 8f;
        [SerializeField, InspectorName("전반")] private Tempo first;
        [SerializeField, InspectorName("체력 절반 이하")] private Tempo second;
        [SerializeField, InspectorName("마지막 코어")] private Tempo last;

        public int MaxHealth => maxHealth;
        public int PulseDamage => pulseDamage;
        public float PulseSpeed => pulseSpeed;
        public int WaveDamage => waveDamage;
        public float TerritoryRadius => territoryRadius;
        public float CoolerClearance => coolerClearance;
        public float StopDistance => stopDistance;
        public float TurnSpeed => turnSpeed;
        public float WaveRadius => waveRadius;
        public float WaveWarning => waveWarning;
        public float WaveRecovery => waveRecovery;
        public float AimTime => aimTime;
        public float LockTime => lockTime;
        public float ExposureSeconds => exposureSeconds;

        // 체력 구간은 코어를 열고 닫는 기준과 일치시킨다.
        public Tempo GetTempo(int health)
        {
            if (health > maxHealth / 2)
                return first;

            return health > maxHealth / 4 ? second : last;
        }
    }
}
