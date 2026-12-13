using UnityEngine;

namespace Blackout.Players
{
    // 작업복의 최대 내구도만 공유하고 플레이 중의 손상은 각 플레이어가 관리한다
    [CreateAssetMenu(fileName = "SurvivalSettings", menuName = "BLACKOUT/Survival Settings")]
    public sealed class SurvivalSettings : ScriptableObject
    {
        [SerializeField, Min(1)] private int maxDurability = 100;

        public int MaxDurability => maxDurability;
    }
}
