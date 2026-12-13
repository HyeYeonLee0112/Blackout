using System;

namespace Blackout.Players
{
    // 수색 한 번의 획득량과 현재 보유량을 같은 단위로 표현한다
    public readonly struct MaterialBundle
    {
        public int Metal { get; }
        public int Fabric { get; }
        public int AmmoParts { get; }
        public int Wire { get; }
        public int Tool { get; }

        // 각 재료의 개수를 받으며 범용 공구는 한 번만 획득한다
        public MaterialBundle(int metal = 0, int fabric = 0, int ammoParts = 0, int wire = 0, int tool = 0)
        {
            Metal = metal;
            Fabric = fabric;
            AmmoParts = ammoParts;
            Wire = wire;
            Tool = tool;
        }
    }

    // 플레이어 한 명의 재료를 보관하고 모든 수량이 확정된 뒤 획득 내역을 알린다
    public sealed class MaterialInventory
    {
        public MaterialBundle Stock { get; private set; }
        public event Action<MaterialBundle> Collected;

        // 수색 보상을 한 번에 합산하고 이번에 추가한 수량을 전달한다
        internal void Collect(MaterialBundle loot)
        {
            Stock = new MaterialBundle(Stock.Metal + loot.Metal, Stock.Fabric + loot.Fabric,
                Stock.AmmoParts + loot.AmmoParts, Stock.Wire + loot.Wire, Stock.Tool + loot.Tool);
            Collected?.Invoke(loot);
        }
    }
}
