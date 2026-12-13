using Blackout.Players;
using UnityEngine;

namespace Blackout.Interactions
{
    // 같은 단자의 짧은 입력은 주입, 길게 누르는 기본 상호작용은 회수로 구분한다
    [DisallowMultipleComponent]
    public sealed class PowerSocket : MonoBehaviour, IInteractable
    {
        private const float RecoverySeconds = 1f;

        [SerializeField] private Player player;
        [SerializeField] private FacilityPower facility;
        [SerializeField] private bool activatesSecurity;

        // 짧은 입력으로 한 칸을 넣을 수 있는지 확인하고 불가능하면 사유를 돌려준다
        internal InteractionInfo GetSupplyInfo()
        {
            return new InteractionInfo("전력 주입", blockedReason: facility.GetSupplyBlockReason(player.Equipment));
        }

        // 길게 누를 때 적용할 회수 시간과 차단 사유를 반환한다
        public InteractionInfo GetInteractionInfo()
        {
            string reason = facility.GetRecoveryBlockReason(player.Equipment);
            return new InteractionInfo("전력 회수", RecoverySeconds, reason, "1초간 길게 누르기");
        }

        // 가능한 입력을 우선 표시하고 두 동작이 모두 가능하면 회수 방법도 함께 안내한다
        internal InteractionInfo GetPrompt()
        {
            InteractionInfo supply = GetSupplyInfo();
            InteractionInfo recovery = GetInteractionInfo();
            if (facility.IsPowered)
            {
                if (!recovery.CanInteract)
                    return new InteractionInfo("전력 회수", blockedReason: recovery.BlockedReason, hint: "충전 완료");

                return new InteractionInfo("전력 회수", RecoverySeconds, hint: "충전 완료 · 1초간 길게 누르기");
            }

            if (supply.CanInteract && recovery.CanInteract)
                return new InteractionInfo(supply.ActionName, hint: "짧게 주입 · 1초간 눌러 회수");

            // 한 칸만 찬 시설은 한쪽 동작이 막혀도 다른 동작을 선택할 수 있다
            if (recovery.CanInteract)
                return new InteractionInfo(recovery.ActionName, RecoverySeconds, hint: "전력 부족 · 1초간 눌러 회수");

            if (facility.Amount > 0 && player.Equipment.IsPowerFull)
                return new InteractionInfo(supply.ActionName, hint: "보유 전력 가득 참 · 짧게 주입");

            // 보안 장치까지 켜지는 단자는 전력을 넣기 직전에만 경고한다
            string hint = activatesSecurity ? "주입 시 포탑 가동" : "짧게 누르기";
            return new InteractionInfo(supply.ActionName, blockedReason: supply.BlockedReason,
                hint: supply.CanInteract ? hint : null);
        }

        // 짧게 눌렀다 놓은 시점에 주입 조건을 다시 확인하고 이동 여부를 반환한다
        internal bool TrySupply()
        {
            return facility.TrySupply(player.Equipment);
        }

        // 회수 시간이 끝나면 한 칸만 가져온다. 실패 시 false와 함께 차단 사유를 전달한다
        public bool TryInteract(out string failureReason)
        {
            bool recovered = facility.TryRecover(player.Equipment);
            failureReason = recovered ? null : facility.GetRecoveryBlockReason(player.Equipment);
            return recovered;
        }
    }
}
