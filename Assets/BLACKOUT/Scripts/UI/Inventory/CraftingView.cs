using Blackout.Players;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Blackout.UI
{
    // HUD의 보관함 위에 선택한 조합법과 두 가지 행동을 보여 준다
    [DisallowMultipleComponent]
    public sealed class CraftingView : MonoBehaviour
    {
        // 한 재료의 보유량과 필요량은 Inspector에서도 한 쌍으로 연결한다
        [System.Serializable]
        private sealed class MaterialRow
        {
            [SerializeField] private TMP_Text owned;
            [SerializeField] private TMP_Text needed;

            public void Show(int count, int cost)
            {
                owned.text = count.ToString();
                needed.text = cost == 0 ? "–" : cost.ToString();
                needed.color = count >= cost ? Cyan : Shortage;
                if (cost == 0)
                    needed.color = Dim;
            }
        }

        // 탭을 옮길 때 제작품, 아이콘, 선택 표시도 함께 이동한다
        [System.Serializable]
        private sealed class ProductTab
        {
            public Supply item;
            public Image button;
            public Image selector;
            public TMP_Text quantity;
            public Sprite icon;
        }

        private const float SplitButtonWidth = 0.49f;
        private static readonly Color Shortage = new Color32(255, 139, 112, 255);
        private static readonly Color Selected = new Color32(39, 51, 57, 255);
        private static readonly Color Idle = new Color32(18, 26, 31, 255);
        private static readonly Color Muted = new Color32(39, 48, 54, 255);
        private static readonly Color Dim = new Color32(147, 162, 170, 255);
        private static readonly Color Cyan = new Color32(120, 221, 230, 255);
        private static readonly Color Amber = new Color32(255, 185, 81, 255);

        [SerializeField] private MaterialRow metal;
        [SerializeField] private MaterialRow fabric;
        [SerializeField] private MaterialRow ammoParts;
        [SerializeField] private MaterialRow wire;
        [SerializeField] private MaterialRow tool;
        [SerializeField] private ProductTab[] tabs;
        [SerializeField] private TMP_Text effect;
        [SerializeField] private Image preview;
        [SerializeField] private TMP_Text productName;
        [SerializeField] private TMP_Text status;
        [SerializeField] private Image craft;
        [SerializeField] private Image use;
        [SerializeField] private Image close;
        [SerializeField] private TMP_Text craftLabel;
        [SerializeField] private TMP_Text useLabel;

        public int TabCount => tabs.Length;
        public Supply ItemAt(int index) => tabs[index].item;

        // 현재 보유량과 필요량을 받아 같은 재료의 두 값을 함께 갱신한다
        public void ShowMaterials(MaterialBundle stock, MaterialBundle cost)
        {
            metal.Show(stock.Metal, cost.Metal);
            fabric.Show(stock.Fabric, cost.Fabric);
            ammoParts.Show(stock.AmmoParts, cost.AmmoParts);
            wire.Show(stock.Wire, cost.Wire);
            tool.Show(stock.Tool, cost.Tool);
        }

        // 선택 표시와 미리보기는 같은 탭을 기준으로 한다
        public void ShowTab(int index, bool selected, string quantity)
        {
            ProductTab tab = tabs[index];
            tab.button.color = selected ? Selected : Idle;
            tab.selector.enabled = selected;
            tab.quantity.text = quantity;
            if (selected)
                preview.sprite = tab.icon;
        }

        public void ShowProduct(string title, string description)
        {
            productName.text = title;
            effect.text = description;
        }

        // 사용 버튼이 없을 때는 제작 버튼이 한 줄을 채운다
        public void ShowActions(string label, bool canCraft, bool showUse, bool canUse)
        {
            use.gameObject.SetActive(showUse);
            float width = showUse ? SplitButtonWidth : 1f;
            craft.rectTransform.anchorMax = new Vector2(width, 1f);
            craftLabel.text = label;
            craft.color = canCraft ? Amber : Muted;
            craftLabel.color = canCraft ? Idle : Dim;
            use.color = canUse ? Cyan : Muted;
            useLabel.color = canUse ? Idle : Dim;
        }

        // 마지막 요청의 결과나 차단 사유를 표시한다
        public void Notify(string message, bool success)
        {
            status.color = success ? Cyan : Amber;
            status.text = message;
        }

        // 한 번의 입력에서는 한 가지 명령만 반환한다
        public InventoryCommand ReadInput(int selected, out int index)
        {
            index = selected;
            bool click = Input.GetMouseButtonDown(0);
            if (click && Contains(close))
                return InventoryCommand.Close;

            for (int i = 0; i < tabs.Length; i++)
            {
                if (Input.GetKeyDown((KeyCode)((int)KeyCode.Alpha1 + i)) || (click && Contains(tabs[i].button)))
                {
                    index = i;
                    return InventoryCommand.Select;
                }
            }

            if (Input.GetKeyDown(KeyCode.LeftArrow) || Input.GetKeyDown(KeyCode.RightArrow))
            {
                int step = Input.GetKeyDown(KeyCode.LeftArrow) ? -1 : 1;
                index = (selected + step + tabs.Length) % tabs.Length;
                return InventoryCommand.Select;
            }

            if (Input.GetKeyDown(KeyCode.C) || (click && Contains(craft)))
                return InventoryCommand.Craft;
            bool pressedUse = Input.GetKeyDown(KeyCode.E) || (click && Contains(use));
            if (use.gameObject.activeSelf && pressedUse)
                return InventoryCommand.Use;

            return InventoryCommand.None;
        }

        // 오버레이 캔버스에서 마우스가 누른 영역을 찾는다
        private bool Contains(Image image)
        {
            return RectTransformUtility.RectangleContainsScreenPoint(image.rectTransform, Input.mousePosition);
        }
    }

    // 보관함에서만 받아들이는 조작이다
    public enum InventoryCommand { None, Select, Craft, Use, Close }
}
