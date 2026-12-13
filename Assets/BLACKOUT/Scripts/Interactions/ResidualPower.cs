using Blackout.Players;
using UnityEngine;

namespace Blackout.Interactions
{
    // 적이 쓰러진 뒤에만 잔해에서 한 번 회수할 수 있는 전력 한 칸을 관리한다
    [DisallowMultipleComponent]
    public sealed class ResidualPower : MonoBehaviour, IInteractable
    {
        private const float RecoverySeconds = 1f;
        private const float GroundSearchDistance = 12f;
        private EquipmentState _equipment;

        internal Vector3 Position { get; private set; }

        // 이동형은 쓰러진 자리, 높이 설치된 고정형은 바로 아래 바닥을 회수 지점으로 등록한다
        internal void Activate(Player player, bool isMobile)
        {
            _equipment = player.Equipment;
            Position = transform.position;
            if (!isMobile && Physics.Raycast(Position, Vector3.down, out RaycastHit floor,
                    GroundSearchDistance, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                Position = floor.point;

            enabled = true;
            player.GetComponent<PlayerInteraction>().RegisterRemains(this);
        }

        // 보유량이 가득 차면 보상은 그대로 두고 HUD에 이유를 표시한다
        public InteractionInfo GetInteractionInfo()
        {
            if (_equipment == null || !isActiveAndEnabled)
                return default;

            if (_equipment.IsPowerFull)
                return new InteractionInfo("잔여 전력 회수", blockedReason: "전력 가득 참");

            return new InteractionInfo("잔여 전력 회수", RecoverySeconds, hint: "1초간 길게 누르기");
        }

        // 전력 변경 알림 중 같은 요청이 다시 들어오더라도 한 번만 지급한다
        public bool TryInteract(out string failureReason)
        {
            InteractionInfo info = GetInteractionInfo();
            failureReason = info.BlockedReason;
            if (!info.CanInteract)
                return false;

            // 잔해는 남기고 회수 기능만 끈 뒤 장비 변경을 알린다
            enabled = false;
            _equipment.AddPower(1);
            return true;
        }
    }
}
