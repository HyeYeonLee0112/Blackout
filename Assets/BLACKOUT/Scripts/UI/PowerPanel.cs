using Blackout.Interactions;
using UnityEngine;

namespace Blackout.UI
{
    // 연결한 시설의 실제 전력량을 표시한다. 한 시설에 여러 표시판을 연결할 수 있다
    [DisallowMultipleComponent]
    public sealed class PowerPanel : MonoBehaviour
    {
        [SerializeField] private FacilityPower facility;
        [SerializeField] private SpriteRenderer indicator;
        [SerializeField] private Sprite empty;
        [SerializeField] private Sprite partial;
        [SerializeField] private Sprite full;
        [SerializeField] private TextMesh overheadLabel;

        // 다시 켜질 때도 현재 보관량부터 표시하고 이후 변경만 구독한다
        private void OnEnable()
        {
            if (facility == null)
                return;

            facility.Changed += Refresh;
            Refresh();
        }

        // 표시판이 꺼져 있는 동안에는 시설 변경을 받지 않는다
        private void OnDisable()
        {
            if (facility != null)
                facility.Changed -= Refresh;
        }

        // 환경 미리보기의 켜짐 상태는 플레이 중인 시설의 실제 보관량을 덮어쓰지 않는다
        public void SetPowered(bool isPowered)
        {
            if (Application.isPlaying && facility != null)
                return;

            indicator.sprite = isPowered ? full : empty;
        }

        // 두 칸 시설은 한 칸만 채워진 상태를 따로 표시하고 승강기 상단 안내도 함께 갱신한다
        private void Refresh()
        {
            if (facility.IsPowered)
                indicator.sprite = full;
            else
                indicator.sprite = facility.Amount == 0 ? empty : partial;

            if (overheadLabel != null)
                overheadLabel.text = $"승강기 전력   {facility.Amount} / {facility.Capacity}";
        }
    }
}
