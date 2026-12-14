using System;
using Random = UnityEngine.Random;

namespace Blackout.Players
{
    // 기본분과 추가분을 분리해 추가 지급한 재료가 다음 보너스에 다시 포함되지 않게 한다.
    public readonly struct SearchReward
    {
        public const int MaterialsPerBonus = 5;

        public MaterialBundle BaseLoot { get; }
        public MaterialBundle Bonus { get; }
        public bool IsLit { get; }
        public bool HasBonus { get; }
        public int Progress { get; }

        internal SearchReward(MaterialBundle loot, bool isLit, int progress)
        {
            BaseLoot = loot;
            IsLit = isLit;
            Progress = progress;
            Bonus = default;
            HasBonus = false;
            if (!isLit)
                return;

            // 공구는 재사용 가능한 장비이므로 수색 재료 수에서 제외한다.
            int total = progress + loot.Metal + loot.Fabric + loot.AmmoParts + loot.Wire;
            Progress = total % MaterialsPerBonus;
            int extra = total / MaterialsPerBonus;
            HasBonus = extra > 0;
            if (HasBonus)
                Bonus = ChooseBonus(loot, extra);
        }

        // 가장 많이 나온 종류가 여러 개일 때만 동률 후보 중 하나를 균등하게 고른다.
        private static MaterialBundle ChooseBonus(MaterialBundle loot, int amount)
        {
            int largest = Math.Max(Math.Max(loot.Metal, loot.Fabric), Math.Max(loot.AmmoParts, loot.Wire));
            int candidates = 0;
            if (loot.Metal == largest) candidates++;
            if (loot.Fabric == largest) candidates++;
            if (loot.AmmoParts == largest) candidates++;
            if (loot.Wire == largest) candidates++;

            int pick = candidates == 1 ? 0 : Random.Range(0, candidates);
            if (loot.Metal == largest && pick-- == 0) return new MaterialBundle(metal: amount);
            if (loot.Fabric == largest && pick-- == 0) return new MaterialBundle(fabric: amount);
            if (loot.AmmoParts == largest && pick-- == 0) return new MaterialBundle(ammoParts: amount);
            return new MaterialBundle(wire: amount);
        }
    }
}
