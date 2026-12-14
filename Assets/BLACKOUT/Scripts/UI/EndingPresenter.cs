using Blackout.Core;
using Blackout.Players;
using UnityEngine;

namespace Blackout.UI
{
    // 송전이 끝난 시점의 플레이 결과를 도시 전경과 함께 한 번만 표시한다
    [RequireComponent(typeof(GameManager))]
    public sealed class EndingPresenter : MonoBehaviour
    {
        [SerializeField] private Player player;
        [SerializeField] private Canvas hud;
        [SerializeField] private Renderer cityWindows;
        [SerializeField] private EndingView endingPrefab;

        private GameManager _game;
        private EndingView _ending;

        // 같은 오브젝트에 있는 진행 관리자를 연결한다
        private void Awake()
        {
            _game = GetComponent<GameManager>();
        }

        // 이미 클리어된 상태에서 다시 활성화해도 결과를 놓치지 않는다
        private void OnEnable()
        {
            _game.StateChanged += ShowEnding;
            ShowEnding(_game.CurrentState);
        }

        // 씬을 떠날 때 상태 변경 구독을 해제한다
        private void OnDisable()
        {
            _game.StateChanged -= ShowEnding;
        }

        // 플레이어 시점과 HUD를 끄고 전력 복구 결과와 메뉴를 표시한다
        private void ShowEnding(GameState state)
        {
            if (state != GameState.Cleared || _ending != null)
                return;

            Camera firstPerson = player.GetComponentInChildren<Camera>();
            firstPerson.gameObject.SetActive(false);
            hud.enabled = false;
            _ending = Instantiate(endingPrefab);
            _ending.Show(_game, cityWindows);
        }
    }
}
