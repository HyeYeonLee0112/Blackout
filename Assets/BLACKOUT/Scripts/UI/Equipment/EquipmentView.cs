using System.Collections;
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

        private const float HighlightSeconds = 0.16f;
        private Color _defaultColor;
        private Vector3 _defaultScale;
        private Coroutine _highlight;

        // 프리팹에서 지정한 숫자의 색상과 크기를 복원용으로 보관한다
        private void Awake()
        {
            _defaultColor = amountLabel.color;
            _defaultScale = amountLabel.rectTransform.localScale;
        }

        // 모드명과 잔량 및 단위를 표시하고 보유 전력만큼 왼쪽부터 채운다
        public void Show(string mode, int amount, string unit, int power)
        {
            ResetHighlight();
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

        // 펄스는 하늘색, 일반 모드는 노란색으로 잔량 변화를 잠시 강조한다
        public void HighlightAmount(bool isPulse)
        {
            if (!isActiveAndEnabled)
                return;

            ResetHighlight();
            Color color = isPulse ? new Color(0.3f, 0.85f, 1f) : new Color(1f, 0.78f, 0.32f);
            _highlight = StartCoroutine(FadeHighlight(color));
        }

        // 강조색과 크기를 원래 값으로 되돌린다
        private IEnumerator FadeHighlight(Color color)
        {
            float elapsed = 0f;
            while (elapsed < HighlightSeconds)
            {
                float t = elapsed / HighlightSeconds;
                amountLabel.color = Color.Lerp(color, _defaultColor, t);
                amountLabel.rectTransform.localScale = _defaultScale * Mathf.Lerp(1.15f, 1f, t);
                yield return null;
                elapsed += Time.deltaTime;
            }

            _highlight = null;
            RestoreAmount();
        }

        // 화면을 닫았다 열어도 이전 강조가 남지 않도록 한다
        private void OnDisable()
        {
            ResetHighlight();
        }

        // 표시할 상태가 달라지면 진행 중인 강조만 취소한다
        private void ResetHighlight()
        {
            if (_highlight == null)
                return;

            StopCoroutine(_highlight);
            _highlight = null;
            RestoreAmount();
        }

        // 숫자의 원본 색상과 크기를 적용한다
        private void RestoreAmount()
        {
            amountLabel.color = _defaultColor;
            amountLabel.rectTransform.localScale = _defaultScale;
        }
    }
}
