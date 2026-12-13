using UnityEngine;

namespace Blackout.Interactions
{
    // PlayerAttack이 충전 펄스 전용 문짝에 개방을 요청한다. E키 시설 회로와 전력을 주고받지 않는다
    [DisallowMultipleComponent]
    public sealed class PulseDoor : MonoBehaviour
    {
        // 문짝의 부모 좌표계에서 닫힌 위치에 더할 이동량으로, 기본값은 위쪽 3유닛이다
        [SerializeField] private Vector3 openOffset = new Vector3(0f, 3f, 0f);

        public bool IsOpen { get; private set; }

        // 닫힌 문을 부모 기준 이동량만큼 한 번 열고 실제로 열렸을 때만 true를 반환한다
        public bool TryOpen()
        {
            // 이미 열린 문에 이동량을 또 더하거나 움직이지 않은 문에 개방 성공을 알리지 않는다
            if (!isActiveAndEnabled || IsOpen || openOffset == Vector3.zero)
                return false;

            transform.localPosition += openOffset;
            IsOpen = true;
            return true;
        }
    }
}
