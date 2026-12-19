using Blackout.Players;
using UnityEngine;

namespace Blackout.Interactions
{
    // 화물과 보급 상자마다 완료 여부를 저장한다. 수색 도중 시선을 돌리면 추첨도 지급도 하지 않는다
    [DisallowMultipleComponent]
    public sealed class LootContainer : MonoBehaviour, IInteractable
    {
        private enum CargoType { Maintenance, Security, SmallSupply }

        [SerializeField] private Player player;
        [SerializeField] private WorklightCircuit worklight;
        [SerializeField] private CargoType cargoType;
        [SerializeField] private TextMesh label;
        [SerializeField] private GameObject supplyMarker;
        [SerializeField, Min(0.1f)] private float searchSeconds = 1.5f;

        private bool _searched;

        internal bool IsLit => worklight != null && worklight.IsLit;
        internal bool Searched => _searched;
        internal bool IsSmallSupply => cargoType == CargoType.SmallSupply;

        // 이미 수색한 상자는 표시만 복원하고 보상을 다시 뽑지 않는다
        internal void MarkSearched()
        {
            _searched = true;
            // 작은 상자는 원거리 문구를 늘리지 않고 뚜껑의 표시등만 끈다.
            if (IsSmallSupply)
            {
                supplyMarker.SetActive(false);
                return;
            }

            label.text = "수색 완료";
            label.color = Color.gray;
        }

        // 매 프레임 조준해도 보상이 바뀌지 않도록 안내 정보만 반환한다
        public InteractionInfo GetInteractionInfo()
        {
            if (_searched)
                return default;

            string action = cargoType switch
            {
                CargoType.SmallSupply => "소형 보급 상자 수색",
                CargoType.Security => "보안 물자 수색",
                _ => "정비 자재 수색"
            };
            string hint = IsLit ? "길게 누르기 · 점등 수색 최대 +20%" : null;
            return new InteractionInfo(action, searchSeconds, hint: hint);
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
            inventory.Collect(RollLoot(inventory.Stock.Tool == 0), IsLit);
            return true;
        }

        // 첫 정비 화물에는 공구를 넣고 각 종류의 기본 재료에 추첨 보상을 더해 반환한다
        private MaterialBundle RollLoot(bool needsTool)
        {
            // 보조 파밍은 현재 조합법에 쓰이는 재료 한 개만 준다. 공구는 정비 화물에서 확보한다.
            if (IsSmallSupply)
            {
                return Random.Range(0, 3) switch
                {
                    0 => new MaterialBundle(metal: 1),
                    1 => new MaterialBundle(fabric: 1),
                    _ => new MaterialBundle(ammoParts: 1)
                };
            }

            // 정비 화물 4개와 보안 화물 2개를 모두 수색하면 일반탄 10묶음분을 확보한다
            const int baseMetal = 5;
            const int baseAmmoParts = 5;
            const int reinforcementChance = 50;
            const int extraWireChance = 30;
            const int extraAmmoChance = 40;
            int roll = Random.Range(0, 100);
            if (cargoType == CargoType.Security)
            {
                if (roll < extraAmmoChance)
                    return new MaterialBundle(ammoParts: baseAmmoParts + 1);

                return new MaterialBundle(ammoParts: baseAmmoParts, metal: 1);
            }

            // 정비 화물 네 곳에서 전력 셀 두 개분을 보장하고, 추가 배선이 나오면 더 일찍 확장할 수 있다.
            int tool = needsTool ? 1 : 0;
            MaterialBundle supplies = new MaterialBundle(metal: baseMetal, wire: 1, tool: tool);
            if (roll < reinforcementChance)
                return supplies.Add(new MaterialBundle(fabric: 2));
            if (roll < reinforcementChance + extraWireChance)
                return supplies.Add(new MaterialBundle(wire: 1));

            return supplies.Add(new MaterialBundle(metal: 2));
        }
    }
}
