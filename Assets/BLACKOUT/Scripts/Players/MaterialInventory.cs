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

        internal MaterialBundle Add(MaterialBundle other)
        {
            return new MaterialBundle(Metal + other.Metal, Fabric + other.Fabric,
                AmmoParts + other.AmmoParts, Wire + other.Wire, Tool + other.Tool);
        }

        // 공구는 부족할 때 별도로 안내하기 위해 조합법에서 검사한다
        internal bool HasMaterials(MaterialBundle cost)
        {
            bool hasParts = Metal >= cost.Metal && AmmoParts >= cost.AmmoParts;
            bool hasSupplies = Fabric >= cost.Fabric && Wire >= cost.Wire;
            return hasParts && hasSupplies;
        }

        // 공구는 재사용하므로 차감하지 않는다
        internal MaterialBundle Spend(MaterialBundle cost)
        {
            return new MaterialBundle(Metal - cost.Metal, Fabric - cost.Fabric,
                AmmoParts - cost.AmmoParts, Wire - cost.Wire, Tool);
        }
    }

    // 플레이어 한 명의 재료를 보관하고 모든 수량이 확정된 뒤 획득 내역을 알린다
    public sealed class MaterialInventory
    {
        private bool _processing;

        public int RepairKits { get; private set; }
        public MaterialBundle Stock { get; private set; }
        public int WorklightProgress { get; private set; }
        public event Action<SearchReward> Collected;
        public event Action Changed;

        // 수색 알림을 보내지 않고 저장한 수량으로 교체한다
        internal void Restore(MaterialBundle materials, int kits, int worklightProgress)
        {
            Stock = materials;
            RepairKits = kits;
            WorklightProgress = worklightProgress >= 0 && worklightProgress < SearchReward.MaterialsPerBonus
                ? worklightProgress : 0;
            Changed?.Invoke();
        }

        // 한 묶음을 전부 받을 수 있는지 먼저 검사한다. 범용 공구는 소모하지 않는다.
        internal bool TryCraft(Recipe recipe, Player player, out string reason)
        {
            reason = _processing ? "처리 중" : recipe.GetCraftBlock(player);
            if (reason != null)
                return false;

            _processing = true;
            try
            {
                Stock = Stock.Spend(recipe.Cost);
                switch (recipe.Item)
                {
                    case Supply.RepairKit:
                        RepairKits++;
                        break;
                    case Supply.Ammo:
                        player.Equipment.AddAmmo(recipe.Amount);
                        break;
                    case Supply.PowerCell:
                        player.Equipment.InstallPowerCell();
                        break;
                }

                Changed?.Invoke();
                return true;
            }
            finally
            {
                _processing = false;
            }
        }

        // 회복 알림에서 재진입해 같은 아이템을 다시 쓰는 것을 막는다
        internal bool TryUse(Recipe recipe, Player player, out string reason)
        {
            reason = _processing ? "사용 중" : recipe.GetUseBlock(player);
            if (reason != null)
                return false;

            _processing = true;
            try
            {
                if (!player.TryRepair(recipe.Amount))
                {
                    reason = "지금은 사용할 수 없음";
                    return false;
                }

                RepairKits--;
                Changed?.Invoke();
                return true;
            }
            finally
            {
                _processing = false;
            }
        }

        // 수색 보상을 한 번에 합산하고 이번에 추가한 수량을 전달한다
        internal void Collect(MaterialBundle loot, bool isLit)
        {
            SearchReward reward = new SearchReward(loot, isLit, WorklightProgress);
            WorklightProgress = reward.Progress;
            Stock = Stock.Add(loot).Add(reward.Bonus);
            Changed?.Invoke();
            Collected?.Invoke(reward);
        }
    }
}
