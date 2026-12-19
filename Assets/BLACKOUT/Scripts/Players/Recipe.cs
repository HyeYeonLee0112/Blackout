namespace Blackout.Players
{
    // 프리팹의 탭 순서와 관계없이 제작품을 식별한다
    public enum Supply { RepairKit = 0, Ammo = 1, PowerCell = 2 }

    // 필요한 재료와 한 개 사용 시 효과를 UI와 제작 판정에서 함께 읽는다
    public sealed class Recipe
    {
        public Supply Item { get; }
        public string Name { get; }
        public MaterialBundle Cost { get; }
        public int Amount { get; }

        // 범용 공구는 보유 여부만 확인하고 소모하지 않는다
        private Recipe(Supply item, string name, MaterialBundle cost, int amount)
        {
            Item = item;
            Name = name;
            Cost = cost;
            Amount = amount;
        }

        private static readonly Recipe RepairKit = new Recipe(Supply.RepairKit, "작업복 수리 키트",
            new MaterialBundle(metal: 1, fabric: 2, tool: 1), 30);
        private static readonly Recipe Ammo = new Recipe(Supply.Ammo, "일반탄",
            new MaterialBundle(ammoParts: 1, metal: 2, tool: 1), 5);

        private static readonly Recipe PowerCell = new Recipe(Supply.PowerCell, "휴대용 전력 셀",
            new MaterialBundle(metal: 4, wire: 2, tool: 1), 1);

        // 선택한 탭의 제작품에 해당하는 조합법만 제공한다
        public static Recipe For(Supply item) => item switch
        {
            Supply.RepairKit => RepairKit,
            Supply.Ammo => Ammo,
            Supply.PowerCell => PowerCell,
            _ => throw new System.ArgumentOutOfRangeException(nameof(item))
        };

        // 부족한 재료가 하나라도 있으면 제작 전에 이유를 표시한다
        public string GetCraftBlock(Player player)
        {
            // 현재 칸이 모두 차 있어도 최대 용량에 도달하기 전까지는 확장할 수 있다.
            if (Item == Supply.PowerCell && !player.Equipment.CanExpandPower)
                return "전력 슬롯 확장 완료";

            MaterialBundle stock = player.Inventory.Stock;
            if (stock.Tool < Cost.Tool)
                return "범용 공구 필요 · 정비 자재 수색";
            if (!stock.HasMaterials(Cost))
                return "재료 부족";

            int freeSpace = EquipmentState.MaxAmmo - player.Equipment.Ammo;
            if (Item == Supply.Ammo && freeSpace < Amount)
                return $"탄약 공간 부족 · {Amount}발 이상 필요";

            return null;
        }

        // 가득 찬 자원에는 소모품을 사용할 수 없다
        public string GetUseBlock(Player player)
        {
            if (Item == Supply.PowerCell)
                return "제작 즉시 장착";
            if (Item == Supply.Ammo)
                return "제작 즉시 지급";
            if (player.Inventory.RepairKits == 0)
                return "보유한 수리 키트 없음";

            return player.Durability >= player.MaxDurability ? "내구도 최대" : null;
        }
    }
}
