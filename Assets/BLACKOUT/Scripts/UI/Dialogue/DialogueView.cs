using Blackout.Dialogue;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Blackout.UI
{
    public sealed class DialogueView : MonoBehaviour
    {
        private const string NextPrompt = "S P A C E   >";

        [SerializeField] private CanvasGroup panel;
        [SerializeField] private TMP_Text speaker;
        [SerializeField] private TMP_Text body;
        [SerializeField] private TMP_Text controls;
        [SerializeField] private TMP_Text prompt;
        [SerializeField] private GameObject skipHint;
        [SerializeField] private Image skipFill;
        [SerializeField] private RectTransform[] bars;
        [SerializeField] private Color highlight;
        [SerializeField, Min(1)] private float charactersPerSecond = 30f;

        private float _elapsed;
        private int _length;

        public bool IsTyping => body.maxVisibleCharacters < _length;

        public void Show(DialogueSequence sequence, DialogueLine line, bool isLast)
        {
            speaker.text = sequence.Speaker;
            controls.text = ControlHintProvider.Format(line.ControlHints);
            prompt.text = isLast ? sequence.CompletionText + "     " + NextPrompt : NextPrompt;
            skipHint.SetActive(sequence.AllowSkip);

            // 먼저 전체 문장의 줄바꿈을 확정해 글자가 나타나는 동안 위치가 흔들리지 않게 한다.
            string color = ColorUtility.ToHtmlStringRGB(highlight);
            body.text = line.Text.Replace("<highlight>", $"<color=#{color}>")
                .Replace("</highlight>", "</color>");
            body.maxVisibleCharacters = int.MaxValue;
            body.ForceMeshUpdate();
            _length = body.textInfo.characterCount;
            _elapsed = 0f;
            body.maxVisibleCharacters = 0;
            prompt.enabled = false;
        }

        // 교전 무전은 자동으로 닫힌다. 브리핑용 입력 안내와 클릭 영역은 사용하지 않는다.
        public void ShowRadio(DialogueSequence sequence, DialogueLine line)
        {
            Show(sequence, line, false);
            panel.blocksRaycasts = false;
            prompt.gameObject.SetActive(false);
            controls.gameObject.SetActive(false);
            skipHint.SetActive(false);
            body.fontSize = 26f;
            speaker.fontSize = 20f;
        }

        public void Reveal()
        {
            body.maxVisibleCharacters = _length;
            prompt.enabled = true;
        }

        // 스프라이트 없는 단색 이미지는 왼쪽 기준으로 폭을 줄여 진행률을 표시한다.
        public void SetSkipProgress(float progress)
        {
            skipFill.rectTransform.localScale = new Vector3(Mathf.Clamp01(progress), 1f, 1f);
        }

        public void Render(float delta, float opacity)
        {
            panel.alpha = opacity;
            _elapsed += delta;
            if (IsTyping)
                body.maxVisibleCharacters = Mathf.FloorToInt(_elapsed * charactersPerSecond);

            prompt.enabled = !IsTyping;
            // 양쪽 파형은 발신 중에만 움직이고 대기할 때는 원래 높이로 돌아간다.
            for (int i = 0; i < bars.Length; i++)
            {
                float pulse = Mathf.Sin(_elapsed * 16f + i * 2f);
                float height = IsTyping ? 0.9f + 0.45f * pulse : 1f;
                bars[i].localScale = new Vector3(1f, height, 1f);
            }
        }
    }
}
