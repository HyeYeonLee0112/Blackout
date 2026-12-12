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

        // 프리팹에 지정한 카메라 기준점을 확인하고 시작 각도를 읽는다
        private void Awake()
        {
            if (viewPivot == null)
            {
                Debug.LogError("FirstPersonLook의 View Pivot에 플레이어의 ViewPivot을 연결하세요.", this);
                enabled = false;
                return;
            }

            _pitch = Mathf.DeltaAngle(0f, viewPivot.localEulerAngles.x);
        }

        // 클릭과 Esc로 커서 잠금을 전환한다. 커서가 잠긴 동안 몸은 좌우로, 카메라 기준점은 위아래로 돌린다.
        private void Update()
        {
            if (Input.GetKeyDown(KeyCode.Escape))
            {
                ReleaseCursor();
                return;
            }

            if (!Application.isFocused || Cursor.lockState != CursorLockMode.Locked)
            {
                if (Application.isFocused && Input.GetMouseButtonDown(0))
                {
                    Cursor.lockState = CursorLockMode.Locked;
                    Cursor.visible = false;
                }

                return;
            }

            Vector2 lookDelta = new Vector2(Input.GetAxisRaw("Mouse X"), Input.GetAxisRaw("Mouse Y"));

            // 마우스 델타는 이번 프레임의 이동량이라 deltaTime을 곱하지 않는다
            float yawDelta = lookDelta.x * mouseSensitivity;
            transform.Rotate(0f, yawDelta, 0f, Space.World);

            // 위아래 회전은 카메라 기준점에만 적용해 몸이 앞으로 기울지 않게 한다.
            _pitch -= lookDelta.y * mouseSensitivity;
            _pitch = Mathf.Clamp(_pitch, -maxPitch, maxPitch);
            viewPivot.localRotation = Quaternion.Euler(_pitch, 0f, 0f);
        }

        // hasFocus가 false면 게임 창이 입력 포커스를 잃은 상태이므로 커서 잠금을 해제한다.
        private void OnApplicationFocus(bool hasFocus)
        {
            if (!hasFocus)
            {
                ReleaseCursor();
            }
        }

        // 시점 제어가 꺼질 때 커서를 다시 움직일 수 있게 한다.
        private void OnDisable()
        {
            ReleaseCursor();
        }

        // 커서 잠금을 해제하고 포인터를 화면에 표시한다.
        private void ReleaseCursor()
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }
    }
}
