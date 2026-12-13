using UnityEngine;

namespace Blackout.UI
{
    // 장치의 전력 상태만 표시하며 실제 전력 소비와 회수는 해당 장치가 담당한다
    [DisallowMultipleComponent]
    public sealed class PowerPanel : MonoBehaviour
    {
        [SerializeField] private SpriteRenderer indicator;
        [SerializeField] private Sprite empty;
        [SerializeField] private Sprite full;

        // 회로 상태가 바뀔 때 아이콘과 수치를 한 번에 교체한다
        public void SetPowered(bool isPowered)
        {
            indicator.sprite = isPowered ? full : empty;
        }
    }
}
