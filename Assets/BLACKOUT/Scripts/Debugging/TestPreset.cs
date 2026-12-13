#if UNITY_EDITOR
using UnityEngine;

namespace Blackout.Debugging
{
    // 테스트 시작 시 사용할 플레이어와 시설의 설정값을 보관하고 읽기 전용으로 제공한다
    [CreateAssetMenu(fileName = "TestPreset", menuName = "BLACKOUT/QA/Test Preset")]
    public sealed class TestPreset : ScriptableObject
    {
        private const float MaxYawOffset = 180f;
        private const float MaxCameraPitch = 80f;

        // 씬을 다시 불러오면 오브젝트가 새로 생성되므로 프리셋에는 지점 이름만 보관한다
        [SerializeField] private string spawnPointName = string.Empty;

        [Header("플레이어")]
        [Tooltip("시작 지점이 바라보는 방향을 기준으로 오른쪽은 양수, 왼쪽은 음수입니다.")]
        [SerializeField, InspectorName("좌우 회전 보정 (°)"), Range(-MaxYawOffset, MaxYawOffset)]
        private float yawOffset;

        [Tooltip("수평 기준으로 위쪽은 음수, 아래쪽은 양수입니다.")]
        [SerializeField, InspectorName("카메라 상하 각도 (°)"), Range(-MaxCameraPitch, MaxCameraPitch)]
        private float cameraPitch;

        [Header("보안문")]
        [SerializeField, InspectorName("전력 공급")] private bool isGatePowered;

        [Header("관제탑")]
        [SerializeField, InspectorName("왼쪽 전력 공급")] private bool isLeftPowered;
        [SerializeField, InspectorName("오른쪽 전력 공급")] private bool isRightPowered;
        [SerializeField, InspectorName("냉각 가동")] private bool isCooling;
        [SerializeField, InspectorName("도시 송전 복구")] private bool isRestored;

        public string SpawnPointName => spawnPointName;
        public float YawOffset => yawOffset;
        public float CameraPitch => cameraPitch;
        public bool IsGatePowered => isGatePowered;
        public bool IsLeftPowered => isLeftPowered;
        public bool IsRightPowered => isRightPowered;
        public bool IsCooling => isCooling;
        public bool IsRestored => isRestored;

        // root의 직계 자식 중 이름이 일치하는 한 지점을 반환하고 누락이나 중복이면 null을 반환한다
        public Transform ResolveSpawnPoint(Transform root)
        {
            if (root == null || string.IsNullOrWhiteSpace(spawnPointName))
                return null;

            Transform match = null;
            foreach (Transform point in root)
            {
                if (point.name != spawnPointName)
                    continue;

                if (match != null)
                    return null;

                match = point;
            }

            return match;
        }
    }
}
#endif
