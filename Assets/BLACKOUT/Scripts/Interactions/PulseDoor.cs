using UnityEngine;

namespace Blackout.Interactions
{
    // 충전 펄스 전용 문짝과 자식 충돌 영역을 함께 이동한다
    [DisallowMultipleComponent]
    public sealed class PulseDoor : MonoBehaviour
    {
        [SerializeField] private Vector3 openOffset = new Vector3(0f, 3f, 0f);

        public bool IsOpen { get; private set; }

        // 닫힌 문을 부모 기준 이동량만큼 한 번 열고 실제로 열렸을 때만 true를 반환한다
        public bool TryOpen()
        {
            if (!isActiveAndEnabled || IsOpen || openOffset == Vector3.zero)
                return false;

            transform.localPosition += openOffset;
            IsOpen = true;
            return true;
        }
    }
}
