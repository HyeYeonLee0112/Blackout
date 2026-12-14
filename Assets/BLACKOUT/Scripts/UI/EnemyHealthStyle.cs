using TMPro;
using UnityEngine;

namespace Blackout.UI
{
    [CreateAssetMenu(menuName = "Blackout/UI/Enemy Health Style")]
    public sealed class EnemyHealthStyle : ScriptableObject
    {
        [Header("피격 표시")]
        [SerializeField] private Vector2 size = new(108f, 6f);
        [SerializeField, Min(0f)] private float gap = 14f;
        [SerializeField, Min(0.1f)] private float visibleSeconds = 3f;
        [SerializeField, Min(0.01f)] private float trailSeconds = 0.4f;
        [SerializeField] private Color background;
        [SerializeField] private Color health;
        [SerializeField] private Color trail;

        [Header("관제탑")]
        [SerializeField] private TMP_FontAsset font;
        [SerializeField] private string guardianName;
        [SerializeField] private string exposedFormat;
        [SerializeField] private string overheat;
        [SerializeField] private Color core;
        [SerializeField] private Vector2 guardianSize = new(760f, 7f);
        [SerializeField] private float top = 110f;
        [SerializeField] private float fontSize = 22f;

        public Vector2 Size => size;
        public float Gap => gap;
        public float VisibleSeconds => visibleSeconds;
        public float TrailSeconds => trailSeconds;
        public Color Background => background;
        public Color Health => health;
        public Color Trail => trail;
        public TMP_FontAsset Font => font;
        public string GuardianName => guardianName;
        public string ExposedFormat => exposedFormat;
        public string Overheat => overheat;
        public Color Core => core;
        public Vector2 GuardianSize => guardianSize;
        public float Top => top;
        public float FontSize => fontSize;
    }
}
