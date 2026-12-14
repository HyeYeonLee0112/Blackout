using UnityEngine;
using UnityEngine.UI;

namespace Blackout.UI
{
    // 좌측 기준으로 실제 체력과 직전 피해량을 겹쳐 그린다. 입력은 기존 HUD로 통과시킨다.
    internal sealed class HealthBarGraphic
    {
        private readonly RectTransform _fill;
        private readonly RectTransform _trail;

        internal RectTransform Root { get; }

        internal HealthBarGraphic(RectTransform layer, string name, Vector2 size, Color fill, EnemyHealthStyle style)
        {
            Root = Strip(layer, name, size, style.Background, 0.5f);
            _trail = Strip(Root, "Recent", size, style.Trail, 0f);
            _fill = Strip(Root, "Health", size, fill, 0f);
            Root.gameObject.SetActive(false);
        }

        internal void SetVisible(bool visible)
        {
            if (Root.gameObject.activeSelf != visible)
                Root.gameObject.SetActive(visible);
        }

        internal void SetValues(float health, float recent)
        {
            _fill.localScale = new Vector3(health, 1f, 1f);
            _trail.localScale = new Vector3(recent, 1f, 1f);
        }

        internal static RectTransform Strip(RectTransform parent, string name, Vector2 size, Color color, float x)
        {
            var image = new GameObject(name, typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            image.color = color;
            image.raycastTarget = false;
            RectTransform rect = image.rectTransform;
            rect.SetParent(parent, false);
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(x, 0.5f);
            rect.sizeDelta = size;
            rect.anchoredPosition = Vector2.zero;
            return rect;
        }
    }
}
