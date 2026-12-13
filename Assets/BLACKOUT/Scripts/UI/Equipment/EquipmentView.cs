using TMPro;
using UnityEngine;

namespace Blackout.UI
{
    // 기존 장비 표시 영역과 전력 칸을 갱신한다
    [DisallowMultipleComponent]
    public sealed class EquipmentView : MonoBehaviour
    {
        [SerializeField] private TMP_Text modeLabel;
        [SerializeField] private TMP_Text amountLabel;
        [SerializeField] private TMP_Text unitLabel;
        [SerializeField] private GameObject[] fullCells;
        [SerializeField] private GameObject[] emptyCells;

        // 모드명과 잔량 및 단위를 표시하고 보유 전력만큼 왼쪽부터 채운다
        public void Show(string mode, int amount, string unit, int power)
        {
            modeLabel.text = mode;
            amountLabel.text = amount.ToString();
            unitLabel.text = unit;
            for (int i = 0; i < fullCells.Length; i++)
            {
                bool filled = i < power;
                fullCells[i].SetActive(filled);
                emptyCells[i].SetActive(!filled);
            }
        }
    }
}
