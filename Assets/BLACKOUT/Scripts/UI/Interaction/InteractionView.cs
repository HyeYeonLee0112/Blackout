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

        internal void ShowPrompt(string actionName, bool requiresHold)
        {
            Show(actionName, promptColor, requiresHold ? DisplayMode.Hold : DisplayMode.Press);
        }

        internal void ShowBlocked(string reason, bool showPowerIcon)
        {
            Show(reason, warningColor, showPowerIcon ? DisplayMode.PowerShortage : DisplayMode.Blocked);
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
