using Blackout.Players;
using UnityEngine;

namespace Blackout.Interactions
{
    // 쓰러진 적이 남긴 전력 한 칸을 E키로 회수한다
    [DisallowMultipleComponent]
    public sealed class ResidualPower : MonoBehaviour, IInteractable
    {
        private EquipmentState _equipment;
        private bool _collected;

        // 적이 쓰러질 때 전력을 받을 플레이어의 장비를 연결한다
        public void Initialize(EquipmentState equipment)
        {
            _equipment = equipment;
        }

        // 보유량이 가득 차면 보상은 그대로 두고 HUD에 이유를 표시한다
        public InteractionInfo GetInteractionInfo()
        {
            if (_equipment == null || _collected)
                return default;

            string reason = _equipment.Power >= EquipmentState.MaxPower ? "전력 가득 참" : null;
            return new InteractionInfo("전력 흡수", blockedReason: reason);
        }

        // 전력 변경 알림 중 같은 요청이 다시 들어오더라도 한 번만 지급한다
        public bool TryInteract(out string failureReason)
        {
            InteractionInfo info = GetInteractionInfo();
            failureReason = info.BlockedReason;
            if (!info.CanInteract || !isActiveAndEnabled)
                return false;

            _collected = true;
            _equipment.AddPower(1);
            gameObject.SetActive(false);
            Destroy(gameObject);
            return true;
        }
    }
}
