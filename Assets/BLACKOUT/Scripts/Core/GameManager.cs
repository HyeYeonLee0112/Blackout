using UnityEngine;

namespace Blackout.Core
{
    // 화물역의 진행 상태와 게임 시작 시 사용할 시간 및 커서 설정을 관리한다
    [DisallowMultipleComponent]
    public sealed class GameManager : MonoBehaviour
    {
        public GameState CurrentState { get; private set; } = GameState.Starting;
        public bool IsPlaying => CurrentState == GameState.Playing;

        // 다른 창이 활성화된 상태에서 시작하면 첫 프레임부터 진행을 멈춘다
        private void Start()
        {
            SetPlaying(Application.isFocused);
        }

        // hasFocus가 false일 때 진행 중인 게임만 멈추고 창으로 돌아와도 클릭을 기다린다
        private void OnApplicationFocus(bool hasFocus)
        {
            if (!hasFocus && IsPlaying)
            {
                SetPlaying(false);
            }
        }

        // 게임 창이 활성화된 뒤 마우스 왼쪽 버튼을 눌러야 진행을 재개한다
        private void Update()
        {
            bool canResume = CurrentState == GameState.Paused && Application.isFocused;
            if (canResume && Input.GetMouseButtonDown(0))
            {
                SetPlaying(true);
            }
        }

        // 일시정지 중에 씬을 떠나도 다음 씬의 시간이 흐르도록 복구한다
        private void OnDestroy()
        {
            if (CurrentState == GameState.Paused)
            {
                Time.timeScale = 1f;
            }
        }

        // isPlaying에 따라 게임 시간과 커서 잠금을 함께 전환한다
        private void SetPlaying(bool isPlaying)
        {
            CurrentState = isPlaying ? GameState.Playing : GameState.Paused;
            Time.timeScale = isPlaying ? 1f : 0f;
            Cursor.lockState = isPlaying ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !isPlaying;
        }
    }
}
