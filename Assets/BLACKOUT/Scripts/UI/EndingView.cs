using System.Collections;
using Blackout.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Blackout.UI
{
    // 검은 배경에서 복구된 도시 일러스트를 먼저 밝히고 결과와 메뉴를 이어서 보여 준다.
    public sealed class EndingView : MonoBehaviour
    {
        [SerializeField] private CanvasGroup result;
        [SerializeField] private CanvasGroup content;
        [SerializeField, Min(0.1f)] private float revealSeconds = 1.8f;
        [SerializeField, Min(0.1f)] private float menuSeconds = 0.85f;
        [SerializeField] private Button restartButton;
        [SerializeField] private Button quitButton;

        public void Show(GameManager game)
        {
            restartButton.onClick.AddListener(game.Restart);
            quitButton.onClick.AddListener(game.QuitGame);
            result.interactable = false;
            result.blocksRaycasts = false;
            result.alpha = 0f;
            content.alpha = 0f;
            StartCoroutine(Reveal());
        }

        private IEnumerator Reveal()
        {
            yield return FadeIn(result, revealSeconds);
            yield return FadeIn(content, menuSeconds);
            result.interactable = true;
            result.blocksRaycasts = true;
            restartButton.Select();
        }

        // 클리어 시 게임 시간은 멈추므로 화면 전환에는 실제 경과 시간을 쓴다.
        private static IEnumerator FadeIn(CanvasGroup group, float duration)
        {
            float elapsed = 0f;
            while (elapsed < duration)
            {
                yield return null;
                elapsed += Time.unscaledDeltaTime;
                group.alpha = Mathf.SmoothStep(0f, 1f, elapsed / duration);
            }
        }
    }
}
