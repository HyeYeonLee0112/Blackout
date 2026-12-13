using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Blackout.UI
{
    // EquipmentPresenter가 전달한 장비 잔량, 충전 진행률, 명중과 문 개방 결과를 HUD에 표시한다
    [DisallowMultipleComponent]
    public sealed class EquipmentView : MonoBehaviour
    {
        // 단위는 게임 시간 기준 초다. 읽어야 하는 문구는 잔량 강조나 명중 표시보다 오래 유지한다
        private const float HighlightSeconds = 0.16f;
        private const float HitSeconds = 0.18f;
        private const float NoticeSeconds = 1.25f;

        [SerializeField] private TMP_Text modeLabel;
        [SerializeField] private TMP_Text amountLabel;
        [SerializeField] private TMP_Text unitLabel;
        [SerializeField] private GameObject[] fullCells;
        [SerializeField] private GameObject[] emptyCells;
        [SerializeField] private Image chargeFill;
        [SerializeField] private GameObject hitMarker;
        [SerializeField] private TMP_Text noticeLabel;

        // 명중 표시와 안내 문구가 공유하는 종료 시각이다. 0이면 표시 중인 결과가 없다
        private float _feedbackUntil;
        private Color _defaultColor;
        private Vector3 _defaultScale;
        // 연속 입력 시 이전 강조 효과가 새 잔량의 색상과 크기를 덮어쓰지 않도록 실행 중인 작업을 보관한다
        private Coroutine _highlight;

        // 프리팹에서 지정한 숫자의 색상과 크기를 복원용으로 보관한다
        private void Awake()
        {
            _defaultColor = amountLabel.color;
            _defaultScale = amountLabel.rectTransform.localScale;
        }

        // 게임 진행 시간으로 표시 시간을 재고 일시정지 중에는 남은 시간을 유지한다
        private void Update()
        {
            if (_feedbackUntil > 0f && Time.time >= _feedbackUntil)
                ClearFeedback();
        }

        // 화면을 닫으면 진행 중인 강조와 결과 표시를 초기화한다
        private void OnDisable()
        {
            ResetHighlight();
            ClearFeedback();
        }

        // 모드명과 잔량 및 단위를 표시하고 보유 전력만큼 왼쪽부터 채운다
        public void Show(string mode, int amount, string unit, int power)
        {
            ResetHighlight();
            ClearFeedback();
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

        // 실제 피해가 적용된 순간 조준점 바깥에 짧은 교차선을 표시한다
        public void ShowHit()
        {
            ClearFeedback();
            hitMarker.SetActive(true);
            _feedbackUntil = Time.time + HitSeconds;
        }

        // 문 개방은 청록색으로, 자원 부족은 주황색으로 표시한다
        public void ShowNotice(string message, bool isWarning)
        {
            ClearFeedback();
            noticeLabel.text = message;
            noticeLabel.color = isWarning ? new Color(1f, 0.66f, 0.36f) : new Color(0.4f, 1f, 0.94f);
            noticeLabel.gameObject.SetActive(true);
            _feedbackUntil = Time.time + NoticeSeconds;
        }

        // 장비 아래 표시선을 왼쪽부터 채우고 전력 부족 시 붉은색으로 표시한다
        public void ShowCharge(float progress, bool hasPower)
        {
            bool visible = progress > 0f;
            if (chargeFill.enabled != visible)
                chargeFill.enabled = visible;

            if (!visible)
                return;

            // 진행률은 0부터 1까지의 비율이다. 왼쪽 끝은 고정하고 오른쪽 끝만 움직인다
            chargeFill.rectTransform.anchorMax = new Vector2(progress, 1f);
            Color charging = new Color(0.12f, 0.52f, 1f);
            Color ready = new Color(0.4f, 1f, 1f);
            Color fillColor = progress >= 1f ? ready : charging;
            // 시간이 다 차도 개방 비용이 부족하면 준비 완료 색상보다 경고색을 우선한다
            chargeFill.color = hasPower ? fillColor : new Color(1f, 0.23f, 0.12f);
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

        // 새 결과나 모드가 이전 안내와 겹치지 않도록 한 번에 지운다
        private void ClearFeedback()
        {
            if (_feedbackUntil <= 0f)
                return;

            _feedbackUntil = 0f;
            hitMarker.SetActive(false);
            noticeLabel.gameObject.SetActive(false);
        }

        // 표시할 상태가 달라지면 진행 중인 강조만 취소한다
        private void ResetHighlight()
        {
            if (_highlight == null)
                return;

            // 중단한 코루틴은 마지막 복원 코드를 실행하지 않으므로 여기서 원래 모양을 복구한다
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
