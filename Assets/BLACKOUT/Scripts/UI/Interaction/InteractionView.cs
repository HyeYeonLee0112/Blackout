using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Blackout.UI
{
    [Serializable]
    internal sealed class InteractionView
    {
        private enum DisplayMode { Hidden, Press, Hold, Progress, Blocked, PowerShortage }

        [SerializeField] private GameObject panel;
        [SerializeField] private GameObject keycap;
        [SerializeField] private TMP_Text action;
        [SerializeField] private TMP_Text hint;
        [SerializeField] private GameObject powerIcon;
        [SerializeField] private GameObject gauge;
        [SerializeField] private Image ring;
        [SerializeField] private Color promptColor;
        [SerializeField] private Color warningColor;

        private DisplayMode _mode;

        // 짧은 입력과 긴 입력을 함께 안내할 때는 단자에서 전달한 문구를 사용한다
        internal void ShowPrompt(string actionName, string holdHint)
        {
            if (holdHint != null && hint.text != holdHint)
                hint.text = holdHint;

            Show(actionName, promptColor, holdHint != null ? DisplayMode.Hold : DisplayMode.Press);
        }

        // 차단 이유와 함께 시설 충전 상태가 있으면 보조 문구로 보여 준다
        internal void ShowBlocked(string reason, bool showPowerIcon, string status)
        {
            Show(reason, warningColor, showPowerIcon ? DisplayMode.PowerShortage : DisplayMode.Blocked);
            if (status != null && hint.text != status)
                hint.text = status;

            hint.gameObject.SetActive(status != null);
        }

        internal void ShowProgress(string label, float progress)
        {
            ring.fillAmount = progress;
            Show(label, ring.color, DisplayMode.Progress);
        }

        internal void Hide()
        {
            _mode = DisplayMode.Hidden;
            if (panel != null && panel.activeSelf)
            {
                panel.SetActive(false);
            }
        }

        private void Show(string label, Color color, DisplayMode mode)
        {
            if (_mode == mode && action.text == label)
                return;

            _mode = mode;
            action.text = label;
            action.color = color;
            keycap.SetActive(mode == DisplayMode.Press || mode == DisplayMode.Hold);
            hint.gameObject.SetActive(mode == DisplayMode.Hold);
            powerIcon.SetActive(mode == DisplayMode.PowerShortage);
            gauge.SetActive(mode == DisplayMode.Progress);
            panel.SetActive(true);
        }
    }
}
