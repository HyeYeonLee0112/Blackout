using UnityEngine;

namespace Blackout.Core
{
    // 화물역과 플레이어 단독 테스트에서 커서 잠금과 표시를 한 쌍으로 관리한다
    internal static class GameCursor
    {
        public static bool IsLocked => Cursor.lockState == CursorLockMode.Locked && !Cursor.visible;

        // isLocked가 참이면 커서를 가운데 고정하고 숨긴다
        public static void SetLocked(bool isLocked)
        {
            Cursor.lockState = isLocked ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !isLocked;
        }

        // GameManager가 없는 테스트 씬에서는 기존 클릭과 Esc 조작을 유지하고 조작 가능 여부를 반환한다
        public static bool CanReadStandaloneInput()
        {
            if (!Application.isFocused || Input.GetKeyDown(KeyCode.Escape))
            {
                SetLocked(false);
                return false;
            }

            if (IsLocked)
                return true;

            if (Input.GetMouseButtonDown(0))
            {
                SetLocked(true);
            }

            return false;
        }
    }
}
