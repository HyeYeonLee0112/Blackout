using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Blackout.UI
{
    // 작업복 수치와 분할 막대, 사망 후 재시도 안내를 표시한다
    [DisallowMultipleComponent]
    public sealed class SurvivalView : MonoBehaviour
    {
        private const float FlashSeconds = 0.4f;

        [SerializeField] private TMP_Text value;
        [SerializeField] private Image[] segments;
        [SerializeField] private GameObject failure;

        private static readonly Color BaseColor = new Color(0.94f, 0.96f, 0.93f);
        private Color _flashColor;
        private float _flashUntil;

        // 마지막 변화의 색상만 남기고 게임 시간에 따라 원래 색으로 되돌린다
        private void Update()
        {
            if (_flashUntil <= 0f)
                return;

            float remaining = _flashUntil - Time.time;
            value.color = Color.Lerp(BaseColor, _flashColor, remaining / FlashSeconds);
            if (remaining <= 0f)
                _flashUntil = 0f;
        }

        // 숫자는 백분율로, 각 칸은 0~1 비율로 표시한다. 손상은 주황색, 수리는 청록색으로 강조한다
        public void Show(int percent, float ratio, int delta, bool isDead)
        {
            value.text = percent.ToString();
            failure.SetActive(isDead);

            // 10칸에서 75%라면 일곱 칸은 가득 차고 여덟 번째 칸만 절반 남는다
            float filled = ratio * segments.Length;
            for (int i = 0; i < segments.Length; i++)
                segments[i].fillAmount = Mathf.Clamp01(filled - i);

            _flashColor = delta < 0 ? new Color(1f, 0.36f, 0.2f) : new Color(0.4f, 1f, 0.85f);
            value.color = delta == 0 ? BaseColor : _flashColor;
            _flashUntil = delta == 0 ? 0f : Time.time + FlashSeconds;
        }
    }
}
