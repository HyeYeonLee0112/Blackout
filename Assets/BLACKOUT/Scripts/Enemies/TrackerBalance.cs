using UnityEngine;

namespace Blackout.Enemies
{
    [CreateAssetMenu(menuName = "Blackout/Combat/TrackerBalance")]
    public sealed class TrackerBalance : EnemyBalance
    {
        [SerializeField, Min(0.05f), InspectorName("순찰 속도")] private float patrolSpeed = 2f;
        [SerializeField, Min(0.05f), InspectorName("추적 속도")] private float chaseSpeed = 5f;
        [SerializeField, Min(0.05f), InspectorName("돌진 진입 거리")] private float dashRange = 4.8f;
        [SerializeField, Min(0.05f), InspectorName("최대 돌진 거리")] private float dashDistance = 4.2f;
        [SerializeField, Min(0.05f), InspectorName("돌진 속도")] private float dashSpeed = 10f;
        [SerializeField, Min(0.05f), InspectorName("돌진 예고 시간")] private float dashWarning = 0.55f;
        [SerializeField, Min(0.05f), InspectorName("돌진 재사용 대기")] private float dashCooldown = 3.5f;
        [SerializeField, Min(0.05f), InspectorName("돌진 후 정지 시간")] private float dashRecovery = 0.9f;

        [Header("추적 중 레이저")]
        [SerializeField, Min(1)] private int laserDamage = 6;
        [SerializeField, Min(0.05f)] private float laserWarning = 0.38f;
        [SerializeField, Min(0.05f)] private float laserDuration = 0.12f;
        [SerializeField, Min(0.05f)] private float laserCooldown = 1.6f;

        [Header("추적 레이저 연출")]
        [SerializeField] private Material laserMaterial;
        [SerializeField] private Color laserColor = new(1f, 0.09f, 0.035f);
        [SerializeField, Min(0f)] private float guideSeconds = 0.15f;
        [SerializeField, Min(0.01f)] private float afterglow = 0.2f;
        [SerializeField, Min(0.01f)] private float beamWidth = 0.24f;
        [SerializeField, Min(0.01f)] private float flareSize = 2.3f;
        [SerializeField, Min(0f)] private float spillIntensity = 6f;
        [SerializeField, Min(0.1f)] private float spillRange = 5.5f;

        public Material LaserMaterial => laserMaterial;
        public Color LaserColor => laserColor;
        public float GuideSeconds => guideSeconds;
        public float Afterglow => afterglow;
        public float BeamWidth => beamWidth;
        public float FlareSize => flareSize;
        public float SpillIntensity => spillIntensity;
        public float SpillRange => spillRange;
        public int LaserDamage => laserDamage;
        public float LaserWarning => laserWarning;
        public float LaserDuration => laserDuration;
        public float LaserCooldown => laserCooldown;
        public float PatrolSpeed => patrolSpeed;
        public float ChaseSpeed => chaseSpeed;
        public float DashRange => dashRange;
        public float DashDistance => dashDistance;
        public float DashSpeed => dashSpeed;
        public float DashWarning => dashWarning;
        public float DashCooldown => dashCooldown;
        public float DashRecovery => dashRecovery;
    }
}
