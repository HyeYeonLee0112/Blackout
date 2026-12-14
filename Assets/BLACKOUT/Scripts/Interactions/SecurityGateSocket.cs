using Blackout.Enemies;
using Blackout.Environment;
using Blackout.Players;
using UnityEngine;
using UnityEngine.AI;

namespace Blackout.Interactions
{
    // 시설 전력 변경에 맞춰 보안문의 동작과 통행 가능 여부를 갱신한다
    [DisallowMultipleComponent]
    [RequireComponent(typeof(FacilityPower))]
    public sealed class SecurityGateSocket : MonoBehaviour
    {
        [SerializeField] private BlackoutSecurityGatePreview gate;
        [SerializeField] private NavMeshObstacle passage;
        [SerializeField] private AudioSource motor;
        [SerializeField] private Player player;
        [SerializeField] private PatrolRoute[] requiredRoutes;

        private FacilityPower _power;
        private bool _approachedFromEntrance;

        public bool HasPassed { get; private set; }

        // 전력을 회수한 뒤에도 한 번 통과한 문은 열린 상태로 유지한다
        internal void Restore(bool passed)
        {
            HasPassed = passed;
            _approachedFromEntrance = false;
            gate.Restore(_power.IsPowered, passed);
            passage.enabled = !gate.IsOpen;
            motor.Stop();
        }
        internal bool IsPowered => _power.IsPowered;
#if UNITY_EDITOR
        internal bool CanPass => gate.IsOpen && !passage.enabled;
#endif
        internal int Remaining => PatrolRoute.CountRemaining(requiredRoutes);

        // 소켓과 같은 오브젝트에 있는 전력 저장소를 한 번만 찾는다
        private void Awake()
        {
            _power = GetComponent<FacilityPower>();
        }

        // 편집기 미리보기와 관계없이 현재 보관량을 적용하고 이후 변경을 구독한다
        private void OnEnable()
        {
            gate.SetPowered(_power.IsPowered);
            passage.enabled = !gate.IsOpen;
            _power.Changed += ApplyPower;
        }

        // 소켓을 다시 활성화할 때 문 동작과 효과음이 중복되지 않도록 구독을 해제한다
        private void OnDisable()
        {
            _power.Changed -= ApplyPower;
        }

        // 문이 다 열리면 순찰 경로를 열고, 입구에서 출구로 문턱을 넘은 경우에만 통과를 확정한다
        private void LateUpdate()
        {
            if (passage.enabled && gate.IsOpen)
                passage.enabled = false;

            if (HasPassed || !_power.IsPowered)
                return;

            Vector3 offset = passage.transform.InverseTransformPoint(player.transform.position) - passage.center;
            Vector3 halfSize = passage.size * 0.5f;
            if (offset.x < -halfSize.x)
                _approachedFromEntrance = true;

            if (!_approachedFromEntrance || offset.x <= halfSize.x)
                return;

            _approachedFromEntrance = false;
            bool withinDoor = Mathf.Abs(offset.z) <= halfSize.z && Mathf.Abs(offset.y) <= halfSize.y + 0.1f;
            if (!withinDoor)
                return;

            HasPassed = true;
            gate.KeepPassageOpen();
        }

        // 이 구역에 배정된 순찰 로봇만 센다. 생성 대기 중에도 잠그고 모두 처치하면 null을 반환한다
        internal string GetLockReason()
        {
            if (HasPassed)
                return "통로 개방 완료";

            int remaining = Remaining;
            return remaining > 0 ? $"추적 로봇 {remaining}대 남음" : null;
        }

        // 첫 통과 후에는 전력을 회수해도 연동 시설만 꺼지고 문과 이동 경로는 열린 채로 유지한다
        private void ApplyPower()
        {
            gate.SetPowered(_power.IsPowered);
            _approachedFromEntrance = false;
            if (HasPassed)
                return;

            passage.enabled = true;
            motor.Play();
        }
    }
}
