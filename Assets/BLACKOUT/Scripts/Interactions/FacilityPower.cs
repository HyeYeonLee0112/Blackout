using System;
using Blackout.Core;
using Blackout.Players;
using UnityEngine;

namespace Blackout.Interactions
{
    // 시설 한 대의 전력을 보관한다. 여러 단자가 있는 시설은 같은 부모의 저장소를 공유한다
    [DisallowMultipleComponent]
    public sealed class FacilityPower : MonoBehaviour
    {
        [SerializeField, Min(1)] private int requiredPower = 1;
        [SerializeField] private bool allowRecovery = true;

        private PowerStorage _storage;

        // 다른 부품이 먼저 켜져도 같은 저장소를 읽고 시설을 다시 켤 때 잔량을 유지한다
        private PowerStorage Storage => _storage ??= new PowerStorage(requiredPower);

        public int Amount => Storage.Amount;
        public int Capacity => Storage.Capacity;
        public bool IsPowered => Storage.IsFull;

        // 주입 또는 회수에 성공한 뒤 시설 동작과 표시를 갱신한다
        public event Action Changed;

        // 장비에서 한 칸을 더 받을 수 없으면 안내 문구를 반환하고 가능하면 null을 반환한다
        public string GetSupplyBlockReason(EquipmentState equipment)
        {
            if (IsPowered)
                return "시설 전력 가득 참";

            return equipment.Power == 0 ? "전력 부족" : null;
        }

        // 장비로 한 칸을 회수할 수 없으면 안내 문구를 반환하고 가능하면 null을 반환한다
        public string GetRecoveryBlockReason(EquipmentState equipment)
        {
            if (!allowRecovery)
                return "전력 회수 불가";

            if (Amount == 0)
                return "회수할 전력 없음";

            return equipment.IsPowerFull ? "전력 가득 참" : null;
        }

        // 장비에서 한 칸을 받는다. 시설이 덜 채워져도 받은 전력은 보관하며 이동 실패 시 false를 반환한다
        public bool TrySupply(EquipmentState equipment)
        {
            if (GetSupplyBlockReason(equipment) != null || !equipment.TrySupplyPower(Storage))
                return false;

            Changed?.Invoke();
            return true;
        }

        // 부분 충전 상태에서도 장비에 한 칸을 돌려준다. 회수가 금지되거나 이동에 실패하면 false를 반환한다
        public bool TryRecover(EquipmentState equipment)
        {
            if (GetRecoveryBlockReason(equipment) != null || !equipment.TryRecoverPower(Storage))
                return false;

            Changed?.Invoke();
            return true;
        }
    }
}
