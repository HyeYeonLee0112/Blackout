using System.Collections;
using Blackout.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Blackout.UI
{
    // 도시 전경을 먼저 보여준 뒤 송전 결과와 다음 조작을 표시한다
    public sealed class EndingView : MonoBehaviour
    {
        [SerializeField] private Camera cityCamera;
        [SerializeField] private Image curtain;
        [SerializeField] private CanvasGroup result;
        [SerializeField] private Button restartButton;
        [SerializeField] private Button quitButton;

        // 전환 중 화면에 보이지 않는 버튼이 입력을 받지 않도록 한다
        public void Show(GameManager game, Renderer cityWindows)
        {
            result.alpha = 0f;
            result.interactable = false;
            result.blocksRaycasts = false;
            restartButton.onClick.AddListener(game.Restart);
            quitButton.onClick.AddListener(game.QuitGame);
            StartCoroutine(RevealCity(cityWindows));
        }

        // 클리어로 게임 시간이 멈춰도 카메라 이동과 화면 전환은 계속 진행한다
        private IEnumerator RevealCity(Renderer cityWindows)
        {
            const float duration = 4f;
            float startFov = cityCamera.fieldOfView;
            float elapsed = 0f;
            // 건물의 어두운 윤곽이 드러난 다음 창문에 불이 들어온다
            cityWindows.enabled = false;
            while (elapsed < duration)
            {
                elapsed = Mathf.Min(duration, elapsed + Time.unscaledDeltaTime);
                float progress = Mathf.SmoothStep(0f, 1f, elapsed / duration);
                cityCamera.fieldOfView = Mathf.Lerp(startFov, startFov - 8f, progress);
                curtain.color = Color.black * (1f - Mathf.InverseLerp(0.1f, 1.1f, elapsed));
                if (elapsed >= 1.25f && !cityWindows.enabled)
                    cityWindows.enabled = true;

                result.alpha = Mathf.InverseLerp(1.5f, 2.2f, elapsed);
                if (!result.interactable && result.alpha >= 1f)
                {
                    result.interactable = true;
                    result.blocksRaycasts = true;
                    restartButton.Select();
                }
                yield return null;
            }
        }
    }
}
