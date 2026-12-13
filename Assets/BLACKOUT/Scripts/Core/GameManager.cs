using System;
using UnityEngine;

namespace Blackout.Core
{
    // 플레이어가 입력을 읽기 전에 진행 상태와 시간, 소리, 커서를 함께 전환한다
    [DefaultExecutionOrder(-100)]
    [DisallowMultipleComponent]
    public sealed class GameManager : MonoBehaviour
    {
        private bool _canResumeWithClick;
        private int _resumeFrame = -1;

        public GameState CurrentState { get; private set; } = GameState.Starting;
        public bool IsPlaying => CurrentState == GameState.Playing;
        public bool CanReadPlayerInput => IsPlaying && Time.frameCount != _resumeFrame
            && Application.isFocused && GameCursor.IsLocked;

        public event Action<GameState> StateChanged;

        // 다른 창에서 시작하면 화면을 클릭할 때까지 기다린다
        private void Start()
        {
            bool isFocused = Application.isFocused;
            _canResumeWithClick = !isFocused;
            ChangeState(isFocused ? GameState.Playing : GameState.Paused);
        }

        // Esc로 직접 멈춘 게임은 창을 전환해도 클릭으로 재개하지 않는다
        private void OnApplicationFocus(bool hasFocus)
        {
            if (!hasFocus && IsPlaying)
            {
                PauseForFocusLoss();
            }
        }

        // Esc 입력을 먼저 소비해 같은 프레임의 클릭으로 다시 상태가 바뀌지 않게 한다
        private void Update()
        {
            if (!Application.isFocused)
                return;

            if (Input.GetKeyDown(KeyCode.Escape))
            {
                if (IsPlaying)
                {
                    Pause();
                }
                else
                {
                    Resume();
                }
                return;
            }

            if (!Input.GetMouseButtonDown(0))
                return;

            if (_canResumeWithClick)
            {
                Resume();
            }
            else if (IsPlaying && !GameCursor.IsLocked)
            {
                // 에디터가 잠금을 해제한 경우 첫 클릭은 커서 복구에만 쓴다
                _resumeFrame = Time.frameCount;
                GameCursor.SetLocked(true);
            }
        }

        // 일시정지 상태로 씬을 떠날 때 전역 정지 설정이 다음 씬에 남지 않게 한다
        private void OnDestroy()
        {
            if (CurrentState == GameState.Paused)
            {
                Time.timeScale = 1f;
                AudioListener.pause = false;
            }
            GameCursor.SetLocked(false);
        }

        // 플레이 중일 때만 수동으로 일시정지한다
        public void Pause()
        {
            if (!IsPlaying)
                return;

            _canResumeWithClick = false;
            ChangeState(GameState.Paused);
        }

        // 게임 창이 활성화된 상태에서만 재개하고 재개 입력은 플레이어에게 넘기지 않는다
        public void Resume()
        {
            if (CurrentState != GameState.Paused || !Application.isFocused)
                return;

            _canResumeWithClick = false;
            _resumeFrame = Time.frameCount;
            ChangeState(GameState.Playing);
        }

        // 창 이탈로 멈췄을 때만 돌아온 뒤 화면 클릭으로 재개할 수 있다
        private void PauseForFocusLoss()
        {
            _canResumeWithClick = true;
            ChangeState(GameState.Paused);
        }

        // nextState에 맞게 시간과 소리, 커서를 적용한 후 구독자에게 한 번 알린다
        private void ChangeState(GameState nextState)
        {
            CurrentState = nextState;
            Time.timeScale = IsPlaying ? 1f : 0f;
            AudioListener.pause = !IsPlaying;
            GameCursor.SetLocked(IsPlaying);
            StateChanged?.Invoke(CurrentState);
        }
    }
}
