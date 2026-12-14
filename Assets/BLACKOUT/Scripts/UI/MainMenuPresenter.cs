using Blackout.Core;
using Blackout.Dialogue;
using UnityEngine;

namespace Blackout.UI
{
    [DefaultExecutionOrder(100)]
    [RequireComponent(typeof(GameManager))]
    public sealed class MainMenuPresenter : MonoBehaviour
    {
        [SerializeField] private Canvas hud;
        [SerializeField] private MainMenuView menuPrefab;
        [SerializeField] private DialogueSequence openingBriefing;
        [SerializeField] private DialoguePresenter dialoguePrefab;

        private DialoguePresenter _briefing;

        private GameManager _game;
        private MainMenuView _menu;

        // GameManager.Start에서 테스트 프리셋과 재시작 여부를 판단하기 전에 등록한다
        private void Awake()
        {
            _game = GetComponent<GameManager>();
            _game.RegisterMainMenu();
        }

        // 구역 관리자가 파일과 씬을 대조한 뒤 이어하기를 활성화한다
        private void Start()
        {
            if (_menu != null)
                _menu.SetContinueAvailable(_game.CanContinue);
        }

        private void OnEnable()
        {
            _game.StateChanged += Refresh;
            Refresh(_game.CurrentState);
        }

        private void OnDisable()
        {
            _game.StateChanged -= Refresh;
        }

        // 플레이에 진입하면 표지와 메뉴 입력을 함께 정리한다
        private void Refresh(GameState state)
        {
            if (state == GameState.MainMenu)
            {
                if (_menu == null)
                {
                    hud.enabled = false;
                    _menu = Instantiate(menuPrefab);
                    _menu.Bind(_game);
                }

                _menu.ShowTitle();
                return;
            }

            if (_menu != null && state == GameState.Settings)
            {
                _menu.ShowSettings(_game.Settings);
                return;
            }

            if (_menu != null)
            {
                _menu.gameObject.SetActive(false);
                Destroy(_menu.gameObject);
                _menu = null;
            }

            // 처음부터 다시 시작하는 경우 표지를 거치지 않고 바로 교신 화면에 진입한다.
            if (state == GameState.Briefing)
            {
                hud.enabled = false;
                if (_briefing == null)
                    ShowBriefing();
                return;
            }

            if (_briefing != null)
            {
                Destroy(_briefing.gameObject);
                _briefing = null;
            }

            if (state == GameState.Playing)
                hud.enabled = true;
        }

        private void ShowBriefing()
        {
            if (openingBriefing == null || openingBriefing.Lines.Count == 0)
            {
                Debug.LogError("시작 브리핑 대사 에셋과 대사 목록을 확인하세요.", this);
                _game.FinishBriefing();
                return;
            }

            _briefing = Instantiate(dialoguePrefab);
            _briefing.Begin(openingBriefing, _game.FinishBriefing);
        }
    }
}
