using System;
using Blackout.Core;
using Blackout.Enemies;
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
        private SecurityGateSocket _securityGate;
        private StationProgress _station;
        private FreightLift _lift;
        private TowerGuardian _guardian;
        private bool _isTransferring;

        internal void SetGuardian(TowerGuardian guardian) => _guardian = guardian;

        // 다른 부품이 먼저 켜져도 같은 저장소를 읽고 시설을 다시 켤 때 잔량을 유지한다
        private PowerStorage Storage => _storage ??= new PowerStorage(requiredPower);

        public int Amount => Storage.Amount;
        public int Capacity => Storage.Capacity;
        public bool IsPowered => Storage.IsFull;

        // 주입 또는 회수에 성공한 뒤 시설 동작과 표시를 갱신한다
        public event Action Changed;

        // 전력을 직접 복원해 주입과 회수 비용을 다시 처리하지 않는다
        internal void Restore(int amount)
        {
            _storage = new PowerStorage(requiredPower, amount);
            Changed?.Invoke();
        }

        // 같은 오브젝트의 시설을 찾는다. 냉각기는 생성된 경비 로봇이 별도로 연결한다
        private void Awake()
        {
            _securityGate = GetComponent<SecurityGateSocket>();
            _station = GetComponent<StationProgress>();
            _lift = GetComponent<FreightLift>();
        }

        // 장비에서 한 칸을 더 받을 수 없으면 안내 문구를 반환하고 가능하면 null을 반환한다
        public string GetSupplyBlockReason(EquipmentState equipment)
        {
            if (!isActiveAndEnabled)
                return "시설 사용 불가";

            if (_guardian != null && !_guardian.CoolingUnlocked)
                return _guardian.Percent > 50 ? "경비 로봇 체력 50% 이하 필요" : "과열 중 · 잠시 대기";
            if (_guardian != null && _guardian.Health == 0)
                return "냉각 완료";

            if (IsPowered)
                return "시설 전력 가득 참";

            string reason = _securityGate?.GetLockReason() ?? _station?.GetLockReason();
            if (reason != null)
                return reason;

            return equipment.Power == 0 ? "전력 부족" : null;
        }

        // 장비로 한 칸을 회수할 수 없으면 안내 문구를 반환하고 가능하면 null을 반환한다
        public string GetRecoveryBlockReason(EquipmentState equipment)
        {
            if (!isActiveAndEnabled)
                return "시설 사용 불가";

            if (!allowRecovery)
                return "전력 회수 불가";

            if (_lift != null && _lift.IsMoving)
                return "승강기 이동 중";

            if (Amount == 0)
                return "회수할 전력 없음";

            return equipment.IsPowerFull ? "전력 가득 참" : null;
        }

        // 장비에서 한 칸을 받는다. 시설이 덜 채워져도 받은 전력은 보관하며 이동 실패 시 false를 반환한다
        public bool TrySupply(EquipmentState equipment)
        {
            if (GetSupplyBlockReason(equipment) != null)
                return false;

            return TryTransfer(equipment, supply: true);
        }

        // 부분 충전 상태에서도 장비에 한 칸을 돌려준다. 회수가 금지되거나 이동에 실패하면 false를 반환한다
        public bool TryRecover(EquipmentState equipment)
        {
            if (GetRecoveryBlockReason(equipment) != null)
                return false;

            return TryTransfer(equipment, supply: false);
        }

        // supply가 참이면 장비에서 시설로 한 칸을 보낸다. 양쪽 변경 알림이 끝나기 전의 재요청은 거절한다
        private bool TryTransfer(EquipmentState equipment, bool supply)
        {
            if (_isTransferring)
                return false;

            _isTransferring = true;
            try
            {
                bool moved = supply ? equipment.TrySupplyPower(Storage) : equipment.TryRecoverPower(Storage);
                if (moved)
                    Changed?.Invoke();

                return moved;
            }
            finally
            {
                _isTransferring = false;
            }
        }
    }
}
