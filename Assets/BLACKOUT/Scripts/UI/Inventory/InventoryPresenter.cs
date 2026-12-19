using Blackout.Players;
using TMPro;
using UnityEngine;

namespace Blackout.UI
{
    // 수색 알림과 보관함의 선택, 조합, 사용 요청을 연결한다
    [DisallowMultipleComponent]
    public sealed class InventoryPresenter : MonoBehaviour
    {
        private const float DisplaySeconds = 2.4f;
        private const float FadeSeconds = 0.25f;

        [SerializeField] private Player player;
        [SerializeField] private GameObject panel;
        [SerializeField] private CraftingView crafting;
        [SerializeField] private CanvasGroup notice;
        [SerializeField] private TMP_Text rewards;

        private float _hideAt;
        private int _selected;

        private Recipe SelectedRecipe => Recipe.For(crafting.ItemAt(_selected));

        // 닫힌 동안에는 수색 알림만 표시하고 열 때 최신 수량을 읽는다
        private void OnEnable()
        {
            if (player == null)
                return;

            player.Inventory.Collected += ShowLoot;
            player.Inventory.Changed += RefreshInventory;
            panel.SetActive(false);
        }

        // 재시작이나 HUD 비활성화 후에 이전 이벤트가 중복 호출되지 않도록 한다
        private void OnDisable()
        {
            if (player != null)
            {
                player.Inventory.Collected -= ShowLoot;
                player.Inventory.Changed -= RefreshInventory;
                if (player.IsInventoryOpen)
                    player.CloseInventory();
            }

            _hideAt = 0f;
            notice.gameObject.SetActive(false);
            panel.SetActive(false);
        }

        // 입력 처리 후 패널을 전환하고 일시정지 중에는 알림 시간을 유지한다
        private void LateUpdate()
        {
            if (player == null)
                return;

            bool show = player.IsInventoryOpen && !player.IsDead;
            if (panel.activeSelf != show)
            {
                panel.SetActive(show);
                if (show)
                {
                    notice.gameObject.SetActive(false);
                    Select(_selected);
                }
            }
            else if (show && Application.isFocused)
            {
                InventoryCommand command = crafting.ReadInput(_selected, out int index);
                HandleCommand(command, index);
            }

            UpdateNotice();
        }

        // 일시정지 동안은 게임 시간과 함께 수색 알림도 멈춘다
        private void UpdateNotice()
        {
            if (!notice.gameObject.activeSelf)
                return;

            float remaining = _hideAt - Time.time;
            notice.alpha = Mathf.Clamp01(remaining / FadeSeconds);
            if (remaining <= 0f || player.IsDead)
                notice.gameObject.SetActive(false);
        }

        // 선택만으로는 재료가 차감되지 않는다
        private void Select(int index)
        {
            _selected = index;
            string reason = SelectedRecipe.GetCraftBlock(player);
            RefreshPanel(reason == null);
            crafting.Notify(reason ?? "제작 가능", reason == null);
        }

        // 화면을 닫은 뒤 들어온 요청을 차단하고 성공과 실패를 구분한다
        private void HandleCommand(InventoryCommand command, int index)
        {
            if (!player.IsInventoryOpen || command == InventoryCommand.None)
                return;
            if (command == InventoryCommand.Close)
            {
                player.CloseInventory();
                panel.SetActive(false);
                return;
            }
            if (command == InventoryCommand.Select)
            {
                Select(index);
                return;
            }

            ApplyAction(command);
        }

        // 제작과 사용은 같은 플레이어 진입점을 통해 상태를 검증한다
        private void ApplyAction(InventoryCommand command)
        {
            Recipe recipe = SelectedRecipe;
            if (command == InventoryCommand.Craft)
            {
                bool success = player.TryCraft(recipe, out string reason);
                string result = recipe.Item switch
                {
                    Supply.Ammo => $"{recipe.Amount}발 지급 완료",
                    Supply.PowerCell => $"슬롯 확장 완료 · {player.Equipment.PowerCapacity}칸",
                    _ => "제작 완료"
                };
                crafting.Notify(success ? $"{recipe.Name}  ·  {result}" : reason, success);
            }
            else if (command == InventoryCommand.Use)
            {
                bool success = player.TryUse(recipe, out string reason);
                crafting.Notify(success ? $"{recipe.Name}  ·  사용 완료" : reason, success);
            }
        }

        // 수량 변경 알림은 버튼과 숫자만 갱신하고 직전 작업의 결과 문구는 유지한다
        private void RefreshInventory()
        {
            if (panel.activeSelf)
                RefreshPanel(SelectedRecipe.GetCraftBlock(player) == null);
        }

        private void RefreshPanel(bool canCraft)
        {
            Recipe recipe = SelectedRecipe;
            crafting.ShowMaterials(player.Inventory.Stock, recipe.Cost);
            for (int i = 0; i < crafting.TabCount; i++)
            {
                string quantity = GetQuantity(crafting.ItemAt(i));
                crafting.ShowTab(i, i == _selected, quantity);
            }

            bool showUse = recipe.Item == Supply.RepairKit;
            bool canUse = showUse && recipe.GetUseBlock(player) == null;
            string label = recipe.Item switch
            {
                Supply.Ammo => $"C    {recipe.Amount}발 제작",
                Supply.PowerCell => "C    전력 슬롯 확장",
                _ => "C    제작"
            };
            crafting.ShowProduct(recipe.Name, GetEffect(recipe));
            crafting.ShowActions(label, canCraft, showUse, canUse);
        }

        // 제작 즉시 장비로 들어가는 품목은 현재 잔량과 용량을 표시한다
        private string GetQuantity(Supply item) => item switch
        {
            Supply.RepairKit => $"보유  {player.Inventory.RepairKits}개",
            Supply.Ammo => $"{player.Equipment.Ammo} / {EquipmentState.MaxAmmo}발",
            Supply.PowerCell => $"{player.Equipment.Power} / {player.Equipment.PowerCapacity}칸",
            _ => throw new System.ArgumentOutOfRangeException(nameof(item))
        };

        private string GetEffect(Recipe recipe) => recipe.Item switch
        {
            Supply.RepairKit => $"내구도  <color=#78DDE6>+{recipe.Amount}</color>    <size=85%>현재 {player.Durability} / {player.MaxDurability}</size>",
            Supply.Ammo => $"<color=#78DDE6>+{recipe.Amount}발</color>   제작 즉시 지급",
            Supply.PowerCell => player.Equipment.CanExpandPower
                ? $"용량 <color=#78DDE6>+1칸</color> · 전력 +1칸   <size=85%>최대 {EquipmentState.MaxPower}칸</size>"
                : $"최대 용량 <color=#78DDE6>{EquipmentState.MaxPower}칸</color> 도달",
            _ => throw new System.ArgumentOutOfRangeException(nameof(recipe))
        };

        // 수색 알림에는 이번에 얻은 재료만 표시한다
        private void ShowLoot(SearchReward reward)
        {
            MaterialBundle loot = reward.BaseLoot;
            MaterialBundle bonus = reward.Bonus;
            string text = LootLine("금속 부품", loot.Metal, bonus.Metal)
                + LootLine("보강 소재", loot.Fabric, bonus.Fabric)
                + LootLine("탄약 부품", loot.AmmoParts, bonus.AmmoParts)
                + LootLine("배선", loot.Wire, bonus.Wire)
                + LootLine("범용 공구", loot.Tool, 0);

            if (reward.IsLit && !reward.HasBonus)
                text += $"<color=#78DDE6>작업등 수색  {reward.Progress}/{SearchReward.MaterialsPerBonus}</color>";

            rewards.text = text.TrimEnd();
            _hideAt = Time.time + DisplaySeconds;
            notice.alpha = 1f;
            notice.gameObject.SetActive(true);
        }

        private static string LootLine(string name, int count, int bonus)
        {
            if (count == 0)
                return "";

            string extra = bonus > 0 ? $"  <color=#78DDE6>작업등 +{bonus}</color>" : "";
            return $"{name}  +{count}{extra}\n";
        }
    }
}
