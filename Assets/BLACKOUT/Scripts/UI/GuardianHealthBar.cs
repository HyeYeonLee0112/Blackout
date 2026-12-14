using Blackout.Enemies;
using TMPro;
using UnityEngine;

namespace Blackout.UI
{
    internal sealed class GuardianHealthBar
    {
        private readonly TowerGuardian _boss;
        private readonly EnemyHealthStyle _style;
        private readonly HealthBarGraphic _bar;
        private readonly TMP_Text _status;
        private readonly RectTransform _first;
        private readonly RectTransform _second;
        private int _lastPercent = -1;
        private int _lastSecond = -1;
        private TowerGuardian.Phase _phase;

        internal GuardianHealthBar(RectTransform layer, TowerGuardian boss, EnemyHealthStyle style)
        {
            _boss = boss;
            _style = style;
            _bar = new HealthBarGraphic(layer, "GuardianHealth", style.GuardianSize, style.Trail, style);
            RectTransform root = _bar.Root;
            root.anchorMin = root.anchorMax = new Vector2(0.5f, 1f);
            root.anchoredPosition = Vector2.down * style.Top;
            _first = AddLamp(0f);
            _second = AddLamp(21f);
            AddLabel("Name", TextAlignmentOptions.Left).text = style.GuardianName;
            _status = AddLabel("Status", TextAlignmentOptions.Right);
            _status.color = style.Core;

            // 과열과 첫 코어 노출의 체력 하한을 표시한다.
            AddTick(0.5f);
            AddTick(0.25f);
        }

        internal void Refresh()
        {
            bool active = _boss.State != TowerGuardian.Phase.Standby && _boss.Health > 0;
            _bar.SetVisible(active);
            if (!active)
                return;

            if (_lastPercent != _boss.Percent)
            {
                _lastPercent = _boss.Percent;
                _bar.SetValues(_lastPercent / 100f, 0f);
                _first.gameObject.SetActive(_lastPercent > 25);
                _second.gameObject.SetActive(_lastPercent > 0);
            }

            bool exposed = _boss.State == TowerGuardian.Phase.Exposed;
            int second = exposed ? _boss.SecondsLeft : 0;
            if (_phase == _boss.State && _lastSecond == second)
                return;

            _phase = _boss.State;
            _lastSecond = second;
            _status.text = _phase switch
            {
                TowerGuardian.Phase.Overheat => _style.Overheat,
                TowerGuardian.Phase.Exposed => string.Format(_style.ExposedFormat, second),
                _ => string.Empty
            };
        }

        private void AddTick(float fraction)
        {
            RectTransform tick = HealthBarGraphic.Strip(_bar.Root, "Threshold",
                new Vector2(2f, 15f), _style.Trail, fraction);
            tick.pivot = Vector2.one * 0.5f;
        }

        private RectTransform AddLamp(float offset)
        {
            RectTransform lamp = HealthBarGraphic.Strip(_bar.Root, "Core",
                Vector2.one * 12f, _style.Core, 0f);
            lamp.anchoredPosition = new Vector2(offset, 27f);
            return lamp;
        }

        private TMP_Text AddLabel(string name, TextAlignmentOptions alignment)
        {
            var label = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI))
                .GetComponent<TextMeshProUGUI>();
            RectTransform rect = label.rectTransform;
            rect.SetParent(_bar.Root, false);
            rect.anchorMin = new Vector2(0f, 0.5f);
            rect.anchorMax = new Vector2(1f, 0.5f);
            rect.sizeDelta = new Vector2(-48f, 40f);
            rect.anchoredPosition = new Vector2(24f, 27f);
            label.font = _style.Font;
            label.fontSize = _style.FontSize;
            label.alignment = alignment;
            label.raycastTarget = false;
            return label;
        }
    }
}
