using System;
using RestartMode = Blackout.Core.StationCheckpoint.RestartMode;
using UnityEngine;
using UnityEngine.SceneManagement;
#if UNITY_EDITOR
using Blackout.Debugging;
#endif

namespace Blackout.Core
{
    // 플레이어가 입력을 읽기 전에 진행 상태와 시간, 소리, 커서를 함께 전환한다
    [DefaultExecutionOrder(-100)]
    [DisallowMultipleComponent]
    public sealed class GameManager : MonoBehaviour
    {
#if UNITY_EDITOR
        [Header("QA 테스트")]
        [SerializeField, InspectorName("테스트 프리셋")] private TestPreset testPreset;
        [SerializeField, InspectorName("시작 지점 부모")] private Transform spawnPointsRoot;
#endif

        private static RestartMode? _pendingRestart;
        private bool _mainMenuRegistered;
        private GameState _settingsOrigin;
        private AudioSource _music;
        private bool _canResumeWithClick;
        private int _resumeFrame = -1;
        private GameSettings _settings;
        private float _originalVolume;

#if UNITY_EDITOR
        public TestPreset TestPreset => testPreset;
        public Transform SpawnPointsRoot => spawnPointsRoot;
#endif

        public GameState CurrentState { get; private set; } = GameState.Starting;
        public GameSettings Settings => _settings ??= GameSettings.Load();
        public bool IsPlaying => CurrentState == GameState.Playing;
        internal StationCheckpoint Checkpoint { get; set; }
        public bool CanContinue => CurrentState == GameState.MainMenu && Checkpoint?.CanContinue == true;
        public bool CanRestart => CurrentState == GameState.Paused
            || CurrentState == GameState.Failed || CurrentState == GameState.Cleared;
        public bool CanReadPlayerInput => IsPlaying && Time.frameCount != _resumeFrame
            && Application.isFocused && GameCursor.IsLocked;

        public event Action<GameState> StateChanged;

        // 에디터에서 새 플레이를 시작할 때 이전 재시작 요청을 이어받지 않는다
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetLaunch() => _pendingRestart = null;

        // 플레이어가 첫 입력을 읽기 전에 저장값을 적용한다
        private void Awake()
        {
            _music = GetComponent<AudioSource>();
            if (_music != null)
                _music.ignoreListenerPause = true;

            _originalVolume = AudioListener.volume;
            AudioListener.volume = Settings.Volume;
        }

        // 다른 창에서 시작하면 화면을 클릭할 때까지 기다린다
        private void Start()
        {
            RestartMode? restart = _pendingRestart;
            _pendingRestart = null;
            bool useMenu = _mainMenuRegistered;
#if UNITY_EDITOR
            if (testPreset != null)
                useMenu = false;
#endif
            // 재도전은 저장 지점이 없어 하역장에서 다시 시작하더라도 브리핑을 반복하지 않는다.
            if (useMenu && !restart.HasValue)
            {
                ChangeState(GameState.MainMenu);
                return;
            }
            if (useMenu && restart == RestartMode.Fresh)
            {
                ChangeState(GameState.Briefing);
                return;
            }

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
            if (!Application.isFocused || CurrentState == GameState.Restarting)
                return;

            if (Input.GetKeyDown(KeyCode.Escape))
            {
                HandleBack();
                return;
            }

            bool canToggleInventory = CurrentState == GameState.Inventory || CanReadPlayerInput;
            if (canToggleInventory && Input.GetKeyDown(KeyCode.Tab))
            {
                if (CurrentState == GameState.Inventory)
                    CloseInventory();
                else
                    OpenInventory();
                return;
            }

            if (CanRestart && Input.GetKeyDown(KeyCode.R))
            {
                Restart();
                return;
            }

            if (Input.GetKeyDown(KeyCode.Q) && CurrentState == GameState.Cleared)
            {
                QuitGame();
                return;
            }

            // 다른 창으로 전환해 일시정지된 경우에만 재개 클릭을 기다린다
            if (_canResumeWithClick && Input.GetMouseButtonDown(0))
            {
                Resume();
            }
        }

        // 에디터가 Esc 처리 후 잠금을 해제한 경우에도 다음 입력 전에 복구한다.
        private void LateUpdate()
        {
            if (!IsPlaying || !Application.isFocused)
                return;

            if (!GameCursor.IsLocked)
                GameCursor.SetLocked(true);
        }

        // 한 번의 Esc로 현재 화면만 닫는다. 결과 화면에서는 재시작 또는 종료를 기다린다
        private void HandleBack()
        {
            switch (CurrentState)
            {
                case GameState.Playing:
                    Pause();
                    break;
                case GameState.Paused:
                    Resume();
                    break;
                case GameState.Settings:
                    CancelSettings();
                    break;
                case GameState.Inventory:
                    CloseInventory();
                    break;
            }
        }

        // 조합 중에는 시간과 플레이어 입력을 멈추고 마우스를 풀어 준다
        internal void OpenInventory()
        {
            if (IsPlaying)
                ChangeState(GameState.Inventory);
        }

        // 닫기 클릭을 게임 입력으로 다시 처리하지 않는다
        internal void CloseInventory()
        {
            if (CurrentState != GameState.Inventory)
                return;

            ReturnToPlay();
        }

        // 정지 또는 재시작 중에 씬을 떠날 때 전역 시간과 오디오 설정을 복구한다
        private void OnDestroy()
        {
            AudioListener.volume = _originalVolume;
            if (!IsPlaying && CurrentState != GameState.Starting)
            {
                Time.timeScale = 1f;
                AudioListener.pause = false;
            }
            GameCursor.SetLocked(false);
        }

        // 시작 화면이 Awake에서 등록된 씬만 시작 입력을 기다린다
        public void RegisterMainMenu()
        {
            if (CurrentState == GameState.Starting)
                _mainMenuRegistered = true;
        }

        // 시작 버튼을 누른 프레임의 클릭은 플레이어에게 전달하지 않는다
        public void StartGame()
        {
            if (CurrentState != GameState.MainMenu || !Application.isFocused)
                return;

            ChangeState(GameState.Briefing);
        }

        public void FinishBriefing()
        {
            if (CurrentState == GameState.Briefing)
                ReturnToPlay();
        }

        // 설정은 시작 화면과 일시정지에서 함께 사용한다. 중복 요청으로 복귀 지점을 덮어쓰지 않는다
        public void OpenSettings()
        {
            if (CurrentState != GameState.Paused && CurrentState != GameState.MainMenu)
                return;

            _settingsOrigin = CurrentState;
            _canResumeWithClick = false;
            ChangeState(GameState.Settings);
        }

        // 적용이 끝나면 설정을 열었던 메뉴로 돌아가 후속 요청을 무시한다
        public void ApplySettings(float sensitivity, float volume)
        {
            if (CurrentState != GameState.Settings)
                return;

            _settings = new GameSettings(sensitivity, volume);
            Settings.Save();
            AudioListener.volume = Settings.Volume;
            ChangeState(_settingsOrigin);
        }

        public void CancelSettings()
        {
            if (CurrentState == GameState.Settings)
                ChangeState(_settingsOrigin);
        }

        // 플레이 중일 때만 수동으로 일시정지한다
        public void Pause()
        {
            if (!IsPlaying)
                return;

            _canResumeWithClick = false;
            ChangeState(GameState.Paused);
        }

        // 에디터에서는 프로젝트를 열어 둔 채 플레이 모드만 끝낸다
        public void QuitGame()
        {
            if (CurrentState != GameState.Cleared && CurrentState != GameState.MainMenu)
                return;

            // 종료 요청 뒤에는 재시작과 추가 종료 요청을 받지 않는다
            ChangeState(GameState.Quitting);
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        // 게임 창이 활성화된 상태에서만 재개하고 재개 입력은 플레이어에게 넘기지 않는다
        public void Resume()
        {
            if (CurrentState != GameState.Paused || !Application.isFocused)
                return;

            ReturnToPlay();
        }

        // 닫기와 재개에 사용한 입력이 같은 프레임에 게임 조작으로 이어지지 않게 한다
        private void ReturnToPlay()
        {
            _canResumeWithClick = false;
            _resumeFrame = Time.frameCount;
            ChangeState(GameState.Playing);
            StartCoroutine(RestoreCursorAfterUI());
        }

        // UI와 에디터가 닫기 입력을 마친 뒤에도 실제 포인터를 다시 숨긴다.
        private System.Collections.IEnumerator RestoreCursorAfterUI()
        {
            yield return new WaitForEndOfFrame();
            if (IsPlaying && Application.isFocused)
                GameCursor.SetLocked(true);

            yield return null;
            if (IsPlaying && Application.isFocused)
                GameCursor.SetLocked(true);
        }

        // 플레이 중에만 실패를 확정해 이미 처리한 결과를 유지한다
        [ContextMenu("테스트/게임 실패")]
        public void Fail()
        {
            if (!IsPlaying)
                return;

            ChangeState(GameState.Failed);
        }

        // 플레이 중에만 클리어 요청을 받아 즉시 결과를 확정한다
        [ContextMenu("테스트/게임 클리어")]
        public void ClearGame()
        {
            if (!IsPlaying)
                return;

            ChangeState(GameState.Cleared);
        }

        // 실패 후에는 마지막 안전 지점에서, 일시정지와 클리어 후에는 처음부터 시작한다
        // 로드를 시작하지 못하면 기존 상태를 유지해 재개 또는 재시작을 다시 요청할 수 있다
        public void Restart()
        {
            if (!CanRestart)
                return;

            ReloadStation(CurrentState == GameState.Failed ? RestartMode.Retry : RestartMode.Fresh);
        }

        public void RestartFromBeginning()
        {
            if (CurrentState == GameState.Failed)
                ReloadStation(RestartMode.Fresh);
        }

        public void ContinueGame()
        {
            if (CanContinue)
                ReloadStation(RestartMode.Continue);
        }

        private void ReloadStation(RestartMode mode)
        {
            Scene scene = gameObject.scene;
            int buildIndex = scene.buildIndex;
            if (buildIndex < 0 || !Application.CanStreamedLevelBeLoaded(buildIndex))
            {
                Debug.LogError($"재시작할 씬이 빌드 목록에 있는지 확인하세요. {scene.path}", this);
                return;
            }

            AsyncOperation load;
            try
            {
                load = SceneManager.LoadSceneAsync(buildIndex, LoadSceneMode.Single);
            }
            catch (Exception exception) when (exception is ArgumentException || exception is UnityException)
            {
                Debug.LogException(exception, this);
                return;
            }

            if (load == null)
            {
                Debug.LogError($"씬을 다시 불러오지 못했습니다. {scene.path}", this);
                return;
            }

            // 새 씬의 Start가 진행을 맡을 때까지 중복 로드와 재개 요청을 막는다
            Checkpoint?.PrepareRestart(mode);
            _pendingRestart = mode;
            _canResumeWithClick = false;
            ChangeState(GameState.Restarting);
        }

        // 창 이탈로 멈췄을 때만 돌아온 뒤 화면 클릭으로 재개할 수 있다
        private void PauseForFocusLoss()
        {
            _canResumeWithClick = true;
            ChangeState(GameState.Paused);
        }

        // 시작 화면과 무전 브리핑에는 음악만 남기고, 일시정지 시에는 재생 위치를 보존한다.
        private void UpdateMusic(GameState state)
        {
            if (_music == null)
                return;

            bool inMenu = state == GameState.MainMenu
                || (state == GameState.Settings && _settingsOrigin == GameState.MainMenu);
            if (inMenu || state == GameState.Briefing || state == GameState.Playing)
                _music.UnPause();
            else
                _music.Pause();
        }

        // nextState에 맞게 시간과 소리, 커서를 적용한 후 구독자에게 한 번 알린다
        private void ChangeState(GameState nextState)
        {
            CurrentState = nextState;
            Time.timeScale = IsPlaying ? 1f : 0f;
            AudioListener.pause = !IsPlaying;
            UpdateMusic(nextState);
            GameCursor.SetLocked(IsPlaying);
            StateChanged?.Invoke(CurrentState);
        }
    }
}
