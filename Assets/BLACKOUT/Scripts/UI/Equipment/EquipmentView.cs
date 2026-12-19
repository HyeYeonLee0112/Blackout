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

        [SerializeField] private Image modeIcon;
        [SerializeField] private Sprite ammoIcon;
        [SerializeField] private Sprite pulseIcon;
        [SerializeField] private TMP_Text chargeLabel;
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
        private bool _isPulse;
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

        // 전력은 중앙에만 표시하고 오른쪽에는 선택한 모드의 잔량 또는 충전 상태를 표시한다
        public void Show(bool isPulse, int ammo, int maxAmmo, int power, int capacity)
        {
            ResetHighlight();
            ClearFeedback();
            _isPulse = isPulse;
            modeIcon.sprite = isPulse ? pulseIcon : ammoIcon;
            modeIcon.color = isPulse ? new Color32(88, 211, 232, 255) : new Color32(255, 174, 61, 255);
            modeLabel.text = isPulse ? "펄스" : "일반탄";
            amountLabel.gameObject.SetActive(!isPulse);
            unitLabel.gameObject.SetActive(!isPulse);
            chargeLabel.gameObject.SetActive(isPulse);
            amountLabel.text = ammo.ToString();
            unitLabel.text = $"/ {maxAmmo}";
            chargeLabel.text = string.Empty;
            SetBar(isPulse ? 0f : (float)ammo / maxAmmo, modeIcon.color);

            ShowPower(power, capacity);
        }

        // 실제로 열린 칸의 양 끝을 기준으로 가운데를 맞춘다. 충전량이 달라져도 줄은 움직이지 않는다.
        private void ShowPower(int power, int capacity)
        {
            RectTransform first = (RectTransform)fullCells[0].transform.parent;
            RectTransform last = (RectTransform)fullCells[capacity - 1].transform.parent;
            RectTransform row = (RectTransform)first.parent;
            float width = last.anchoredPosition.x + last.rect.width;
            row.anchoredPosition = new Vector2(-width * 0.5f, row.anchoredPosition.y);

            for (int i = 0; i < fullCells.Length; i++)
            {
                fullCells[i].SetActive(i < power);
                emptyCells[i].SetActive(i >= power && i < capacity);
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

        // 일반탄 모드에서는 매 프레임 들어오는 충전 정보가 잔량 표시를 덮지 않게 한다
        public void ShowCharge(float progress, bool hasPower)
        {
            if (!_isPulse)
                return;

            if (progress <= 0f)
            {
                chargeLabel.text = string.Empty;
                chargeFill.enabled = false;
                return;
            }

            string status = progress >= 1f ? "충전 완료" : "충전 중";
            chargeLabel.text = hasPower ? status : "전력 부족";
            chargeLabel.color = hasPower ? modeIcon.color : new Color32(255, 100, 80, 255);
            SetBar(progress, chargeLabel.color);
        }

        // 같은 막대를 일반탄 보유 비율과 펄스 충전 진행률에 공통으로 사용한다
        private void SetBar(float ratio, Color color)
        {
            chargeFill.enabled = ratio > 0f;
            chargeFill.rectTransform.anchorMax = new Vector2(Mathf.Clamp01(ratio), 1f);
            chargeFill.color = color;
        }

        // 일반탄 잔량이 줄어든 순간 숫자를 잠시 강조한다
        public void HighlightAmount()
        {
            if (!isActiveAndEnabled || _isPulse)
                return;

            ResetHighlight();
            _highlight = StartCoroutine(FadeHighlight(modeIcon.color));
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
