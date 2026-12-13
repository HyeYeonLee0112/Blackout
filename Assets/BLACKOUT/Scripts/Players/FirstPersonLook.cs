using UnityEngine;

namespace Blackout.Players
{
    // 몸의 좌우 방향과 카메라의 상하 각도를 따로 관리한다
    [DisallowMultipleComponent]
    public class FirstPersonLook : MonoBehaviour
    {
        [SerializeField] private Transform viewPivot;
        [SerializeField, Min(0.01f)] private float mouseSensitivity = 0.12f;
        [SerializeField, Range(1f, 89f)] private float maxPitch = 80f;

        private float _pitch;

        internal float CurrentPitch => Mathf.DeltaAngle(0f, viewPivot.localEulerAngles.x);

        // 프리팹에 지정한 카메라 기준점을 확인하고 시작 각도를 읽는다
        private void Awake()
        {
            if (viewPivot == null)
            {
                Debug.LogError("FirstPersonLook의 View Pivot에 플레이어의 ViewPivot을 연결하세요.", this);
                enabled = false;
                return;
            }

            _pitch = CurrentPitch;
        }

        // mouseDelta는 이번 프레임의 마우스 이동량이므로 시간은 곱하지 않는다
        public void RotateView(Vector2 mouseDelta)
        {
            float yawChange = mouseDelta.x * mouseSensitivity;
            transform.Rotate(Vector3.up, yawChange, Space.World);

            // 플레이어 몸을 기울이지 않아 위를 보고 걸어도 지면을 따라 이동한다
            SetPitch(_pitch - mouseDelta.y * mouseSensitivity);
        }

        // 다음 마우스 입력이 현재 카메라 각도에서 이어지도록 두 값을 함께 갱신한다
        internal void SetPitch(float pitch)
        {
            _pitch = Mathf.Clamp(pitch, -maxPitch, maxPitch);
            viewPivot.localRotation = Quaternion.Euler(_pitch, 0f, 0f);
        }
    }
}
