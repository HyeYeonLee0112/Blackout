using Blackout.Players;
using UnityEngine;

namespace Blackout.Interactions
{
    // 지상 컨테이너마다 완료 여부를 저장한다. 수색 도중 시선을 돌리면 추첨도 지급도 하지 않는다
    [DisallowMultipleComponent]
    public sealed class LootContainer : MonoBehaviour, IInteractable
    {
        private enum CargoType { Maintenance, Security }

        [SerializeField] private Player player;
        [SerializeField] private CargoType cargoType;
        [SerializeField] private TextMesh label;
        [SerializeField, Min(0.1f)] private float searchSeconds = 1.5f;

        private bool _searched;

        internal bool Searched => _searched;

        // 이미 수색한 상자는 표시만 복원하고 보상을 다시 뽑지 않는다
        internal void MarkSearched()
        {
            _searched = true;
            label.text = "수색 완료";
            label.color = Color.gray;
        }

        // 매 프레임 조준해도 보상이 바뀌지 않도록 안내 정보만 반환한다
        public InteractionInfo GetInteractionInfo()
        {
            if (_searched)
                return default;

            string action = cargoType == CargoType.Maintenance ? "정비 자재 수색" : "보안 물자 수색";
            return new InteractionInfo(action, searchSeconds);
        }

        // 누르기가 끝난 뒤에만 호출한다. 중복 요청이면 실패 사유를 전달하고 false를 반환한다
        public bool TryInteract(out string failureReason)
        {
            failureReason = _searched ? "수색 완료" : null;
            if (_searched || !isActiveAndEnabled)
                return false;

            // 획득 알림에서 같은 상자를 다시 요청해도 한 번만 지급한다
            MarkSearched();
            MaterialInventory inventory = player.Inventory;
            inventory.Collect(RollLoot(inventory.Stock.Tool == 0));
            return true;
        }

        // 첫 정비 화물에는 공구를 넣고 각 종류의 기본 재료에 추첨 보상을 더해 반환한다
        private MaterialBundle RollLoot(bool needsTool)
        {
            // 정비 화물 4개와 보안 화물 2개를 모두 수색하면 일반탄 8묶음분을 확보한다
            const int baseMetal = 4;
            const int baseAmmoParts = 4;
            const int reinforcementChance = 50;
            const int wiringChance = 30;
            const int extraAmmoChance = 40;
            int roll = Random.Range(0, 100);
            if (cargoType == CargoType.Security)
            {
                if (roll < extraAmmoChance)
                    return new MaterialBundle(ammoParts: baseAmmoParts + 1);

                return new MaterialBundle(ammoParts: baseAmmoParts, metal: 1);
            }

            int tool = needsTool ? 1 : 0;
            if (roll < reinforcementChance)
                return new MaterialBundle(metal: baseMetal, fabric: 2, tool: tool);
            if (roll < reinforcementChance + wiringChance)
                return new MaterialBundle(metal: baseMetal, wire: 1, tool: tool);

            return new MaterialBundle(metal: baseMetal + 2, tool: tool);
        }
    }
}
