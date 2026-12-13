using UnityEngine;

namespace Blackout.Core
{
    // 화물역의 진행 상태와 게임 시작 시 사용할 시간 및 커서 설정을 관리한다
    [DisallowMultipleComponent]
    public sealed class GameManager : MonoBehaviour
    {
        public GameState CurrentState { get; private set; } = GameState.Starting;
        public bool IsPlaying => CurrentState == GameState.Playing;

        // 활성 창에서 시작할 때 커서를 잠그고 조작을 허용한다
        private void Start()
        {
            CurrentState = GameState.Playing;
            Time.timeScale = 1f;
            if (Application.isFocused)
            {
                Cursor.lockState = CursorLockMode.Locked;
                Cursor.visible = false;
            }
        }
    }
}
