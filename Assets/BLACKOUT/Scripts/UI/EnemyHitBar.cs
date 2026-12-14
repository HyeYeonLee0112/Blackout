using Blackout.Enemies;
using UnityEngine;

namespace Blackout.UI
{
    internal sealed class EnemyHitBar : System.IDisposable
    {
        private readonly Enemy _enemy;
        private readonly Collider _body;
        private readonly RectTransform _layer;
        private readonly EnemyHealthStyle _style;
        private readonly HealthBarGraphic _bar;
        private float _until;
        private float _previous;

        internal EnemyHitBar(RectTransform layer, Enemy enemy, EnemyHealthStyle style)
        {
            _layer = layer;
            _enemy = enemy;
            _body = enemy.GetComponent<Collider>();
            _style = style;
            _bar = new HealthBarGraphic(layer, enemy.name, style.Size, style.Health, style);
            enemy.Damaged += OnDamage;
        }

        public void Dispose()
        {
            _enemy.Damaged -= OnDamage;
        }

        internal void Refresh(Camera camera)
        {
            bool expired = Time.time >= _until || _enemy.Health == 0;
            if (expired || !_enemy.isActiveAndEnabled)
            {
                _bar.SetVisible(false);
                return;
            }

            Bounds bounds = _body.bounds;
            Vector3 point = bounds.center + Vector3.up * bounds.extents.y;
            Vector3 screen = camera.WorldToScreenPoint(point);
            bool onScreen = screen.z > 0f && camera.pixelRect.Contains(screen);
            if (!onScreen || IsHidden(camera, bounds.center))
            {
                _bar.SetVisible(false);
                return;
            }

            // 시점과 화면 해상도가 바뀌어도 실제 머리 위의 간격은 HUD 기준으로 유지한다.
            RectTransformUtility.ScreenPointToLocalPointInRectangle(_layer, screen, null, out Vector2 local);
            _bar.Root.anchoredPosition = local + Vector2.up * _style.Gap;
            float fraction = (float)_enemy.Health / _enemy.MaxHealth;
            float elapsed = _style.VisibleSeconds - (_until - Time.time);
            _bar.SetValues(fraction, Mathf.Lerp(_previous, fraction, elapsed / _style.TrailSeconds));
            _bar.SetVisible(true);
        }

        private void OnDamage(int previousHealth)
        {
            _previous = (float)previousHealth / _enemy.MaxHealth;
            _until = Time.time + _style.VisibleSeconds;
        }

        // 벽 너머의 적 위치가 노출되지 않도록 현재 시야에 들어온 피격 대상만 검사한다.
        private bool IsHidden(Camera camera, Vector3 center)
        {
            if (!Physics.Linecast(camera.transform.position, center, out RaycastHit hit,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                return false;

            return !hit.transform.IsChildOf(_enemy.transform);
        }
    }
}
