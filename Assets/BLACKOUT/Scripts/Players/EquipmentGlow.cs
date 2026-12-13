using UnityEngine;

namespace Blackout.Players
{
    // 원본 재질은 유지하고 플레이어 모델의 발광만 모드에 맞춰 바꾼다
    [DisallowMultipleComponent]
    public sealed class EquipmentGlow : MonoBehaviour
    {
        [SerializeField] private Player player;
        [SerializeField] private Renderer[] surfaces;

        private static readonly int EmissionColor = Shader.PropertyToID("_EmissionColor");
        private MaterialPropertyBlock _properties;

        // 재질을 복제하지 않고 표시값만 덮어쓸 공간을 준비한다
        private void Awake()
        {
            _properties = new MaterialPropertyBlock();
        }

        // 다시 나타날 때도 현재 모드를 즉시 반영한다
        private void OnEnable()
        {
            player.Equipment.ModeChanged += ShowMode;
            ShowMode(player.Equipment.Mode);
        }

        // 비활성화된 동안에는 모드 변경을 받지 않는다
        private void OnDisable()
        {
            player.Equipment.ModeChanged -= ShowMode;
        }

        // 일반 모드는 발광을 끄고 펄스 모드는 재질의 원래 발광색을 표시한다
        private void ShowMode(WeaponMode mode)
        {
            foreach (Renderer surface in surfaces)
            {
                surface.GetPropertyBlock(_properties);
                Color color = mode == WeaponMode.Pulse
                    ? surface.sharedMaterial.GetColor(EmissionColor)
                    : Color.black;
                _properties.SetColor(EmissionColor, color);
                surface.SetPropertyBlock(_properties);
            }
        }
    }
}
