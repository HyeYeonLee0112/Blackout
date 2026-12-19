using Blackout.Players;
using UnityEngine;

namespace Blackout.Interactions
{
    // 같은 단자의 짧은 입력은 주입, 길게 누르는 기본 상호작용은 회수로 구분한다
    [DisallowMultipleComponent]
    public sealed class PowerSocket : MonoBehaviour, IInteractable
    {
        private const float RecoverySeconds = 1f;
        private const float ReserveSeconds = 3f;

        [SerializeField] private Player player;
        [SerializeField] private FacilityPower facility;
        [SerializeField] private bool activatesSecurity;
        [SerializeField] private bool reserveOnly;
        [Tooltip("비상 보급 시 회수 가능한 전력을 합산할 시설. 비워 두면 보급하지 않는다.")]
        [SerializeField] private FacilityPower[] reserveSources = System.Array.Empty<FacilityPower>();

        private FreightLift _lift;
        private FacilityPower _reserveLift;

        private void Awake()
        {
            _lift = facility.GetComponent<FreightLift>();
            if (reserveOnly)
                _reserveLift = System.Array.Find(reserveSources, source => source != null && source.TryGetComponent<FreightLift>(out _));
        }

        // 빈 정비 단자에서만 보급한다. 이미 넣어 둔 전력은 기존 회수 동작을 우선한다
        private bool GetReserve(out int ammo, out int power)
        {
            ammo = 0;
            power = 0;
            if (reserveSources.Length == 0 || facility.Amount != 0 || !facility.isActiveAndEnabled)
                return false;

            EquipmentState equipment = player.Equipment;
            if (equipment.Ammo == 0)
            {
                Recipe recipe = Recipe.For(Supply.Ammo);
                if (recipe.GetCraftBlock(player) != null)
                    ammo = recipe.Amount;
            }

            // 냉각기와 승강기에 필요한 두 칸 중 같은 구역에서 회수할 수 없는 양만 채운다
            int available = equipment.Power;
            foreach (FacilityPower source in reserveSources)
                available += source.Amount;

            int target = _reserveLift != null ? _reserveLift.Capacity : 2;
            power = Mathf.Max(0, target - available);
            return ammo > 0 || power > 0;
        }

        // 짧은 입력으로 한 칸을 넣을 수 있는지 확인하고 불가능하면 사유를 돌려준다
        internal InteractionInfo GetSupplyInfo()
        {
            if (reserveOnly)
                return new InteractionInfo("P1 비상 보급", blockedReason: "전력 주입 불가");

            return new InteractionInfo("전력 주입", blockedReason: facility.GetSupplyBlockReason(player.Equipment));
        }

        // 길게 누르면 단자에 남은 전력을 회수하고 빈 정비 단자에서는 비상 보급을 받는다
        public InteractionInfo GetInteractionInfo()
        {
            if (GetReserve(out int ammo, out int power))
            {
                string action = "탄약·전력 보급";
                if (ammo == 0)
                    action = "비상 전력 보급";
                else if (power == 0)
                    action = "비상 탄약 보급";
                if (reserveOnly && power > 0)
                    action = ammo == 0 ? "전력 부족 · 비상 보급" : "탄약·전력 부족 · 비상 보급";

                return new InteractionInfo(action, ReserveSeconds, hint: "3초간 길게 누르기");
            }

            if (reserveOnly && facility.Amount == 0)
                return GetReserveStatus();

            string reason = facility.GetRecoveryBlockReason(player.Equipment);
            if (reserveOnly)
                return new InteractionInfo("이전 전력 반환", RecoverySeconds, reason, "1초간 길게 누르기");
            return new InteractionInfo("전력 회수", RecoverySeconds, reason, "1초간 길게 누르기");
        }

        // P1은 비상 보급 전용이다. 필요한 전력을 확보한 뒤에는 실제 충전 위치를 알려 준다.
        private InteractionInfo GetReserveStatus()
        {
            const string action = "P1 비상 보급";
            if (_reserveLift == null || !facility.isActiveAndEnabled)
                return new InteractionInfo(action, blockedReason: "보급 단자 사용 불가");
            if (_reserveLift.IsPowered)
                return new InteractionInfo(action, blockedReason: "승강기 충전 완료", hint: "L1 승강장으로 이동");

            return new InteractionInfo(action, blockedReason: "휴대 전력 충분", hint: "옆 L1 또는 승강판에서 충전");
        }

        // 가능한 입력을 우선 표시하고 두 동작이 모두 가능하면 회수 방법도 함께 안내한다
        internal InteractionInfo GetPrompt()
        {
            if (reserveOnly)
                return GetInteractionInfo();

            InteractionInfo supply = GetSupplyInfo();
            InteractionInfo recovery = GetInteractionInfo();
            if (_lift != null)
                return GetLiftPrompt(supply, recovery);
            if (recovery.CanInteract && facility.Amount == 0)
            {
                if (!supply.CanInteract)
                    return recovery;
                return new InteractionInfo(supply.ActionName, hint: "짧게 주입 · 3초간 눌러 보급");
            }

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

        // 부분 충전 상태에서 회수를 우선 안내하면 한 칸을 넣고 빼는 동작만 반복하게 된다.
        private InteractionInfo GetLiftPrompt(InteractionInfo supply, InteractionInfo recovery)
        {
            if (facility.IsPowered)
            {
                string next = recovery.CanInteract ? "L1 승강장으로 이동 · 1초간 눌러 회수" : "L1 승강장으로 이동";
                return new InteractionInfo("승강기 충전 완료", RecoverySeconds, recovery.BlockedReason, next);
            }

            if (supply.CanInteract)
            {
                int missing = facility.Capacity - facility.Amount;
                string hint = missing > 1 ? "E 짧게 두 번 · 한 번에 한 칸" : "E 짧게 한 번 더";
                if (player.Equipment.Power < missing)
                    hint = "먼저 P1에서 E 3초 · 전력 보급";
                string action = $"승강기 충전 {facility.Amount}/{facility.Capacity}";
                return new InteractionInfo(action, hint: hint);
            }

            const string refill = "전력 부족 · P1에서 E 3초";
            if (recovery.CanInteract)
                return new InteractionInfo(recovery.ActionName, RecoverySeconds, hint: refill);

            return new InteractionInfo(supply.ActionName, blockedReason: supply.BlockedReason, hint: "P1에서 E 3초 · 비상 보급");
        }

        // 짧게 눌렀다 놓은 시점에 주입 조건을 다시 확인하고 이동 여부를 반환한다
        internal bool TrySupply()
        {
            return isActiveAndEnabled && !reserveOnly && facility.TrySupply(player.Equipment);
        }

        // 누르고 있는 동안 자원량이 바뀔 수 있으므로 완료 시점에 다시 확인한다
        public bool TryInteract(out string failureReason)
        {
            if (GetReserve(out int ammo, out int power))
            {
                if (ammo > 0)
                    player.Equipment.AddAmmo(ammo);
                if (power > 0)
                    player.Equipment.AddPower(power);
                failureReason = null;
                return true;
            }

            bool recovered = facility.TryRecover(player.Equipment);
            failureReason = recovered ? null : facility.GetRecoveryBlockReason(player.Equipment);
            return recovered;
        }
    }
}
