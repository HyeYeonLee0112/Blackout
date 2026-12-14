using Blackout.Core;
using Blackout.Enemies;
using UnityEngine;

namespace Blackout.UI
{
    // EnemyEncounter가 Start에서 생성한 적을 한 번만 연결한다.
    [DefaultExecutionOrder(120)]
    public sealed class EnemyHealthPresenter : MonoBehaviour
    {
        [SerializeField] private Canvas hud;
        [SerializeField] private GameManager game;
        [SerializeField] private StationProgress progress;
        [SerializeField] private EnemyEncounter encounter;
        [SerializeField] private EnemyHealthStyle style;

        private EnemyHitBar[] _bars;
        private GuardianHealthBar _guardian;
        private RectTransform _layer;
        private Camera _camera;

        private void Start()
        {
            _camera = Camera.main;
            _layer = new GameObject("EnemyHealth", typeof(RectTransform)).GetComponent<RectTransform>();
            _layer.SetParent(hud.transform, false);
            _layer.anchorMin = Vector2.zero;
            _layer.anchorMax = Vector2.one;
            _layer.sizeDelta = Vector2.zero;
            _layer.SetAsFirstSibling();

            Enemy[] units = encounter.GetComponentsInChildren<Enemy>(true);
            _bars = new EnemyHitBar[units.Length];
            for (int i = 0; i < units.Length; i++)
                _bars[i] = new EnemyHitBar(_layer, units[i], style);

            _guardian = new GuardianHealthBar(_layer, progress.Guardian, style);
        }

        private void LateUpdate()
        {
            if (_layer.gameObject.activeSelf != game.IsPlaying)
                _layer.gameObject.SetActive(game.IsPlaying);
            if (!game.IsPlaying)
                return;

            foreach (EnemyHitBar bar in _bars)
                bar.Refresh(_camera);

            _guardian.Refresh();
        }

        private void OnDestroy()
        {
            if (_bars == null)
                return;

            foreach (EnemyHitBar bar in _bars)
                bar.Dispose();
        }
    }
}
