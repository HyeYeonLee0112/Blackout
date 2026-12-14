using Blackout.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Blackout.UI
{
    public sealed class MainMenuView : MonoBehaviour
    {
        [SerializeField] private GameObject titlePanel;
        [SerializeField] private Button continueButton;
        [SerializeField] private Button startButton;
        [SerializeField] private Button settingsButton;
        [SerializeField] private Button quitButton;

        [SerializeField] private GameObject settingsPanel;
        [SerializeField] private Slider sensitivity;
        [SerializeField] private Slider volume;
        [SerializeField] private TMP_Text sensitivityValue;
        [SerializeField] private TMP_Text volumeValue;
        [SerializeField] private Button applyButton;
        [SerializeField] private Button cancelButton;

        // 생성 시 한 번만 연결한다. 슬라이더를 움직여도 적용 전에는 게임 설정을 바꾸지 않는다
        public void Bind(GameManager game)
        {
            continueButton.onClick.AddListener(game.ContinueGame);
            startButton.onClick.AddListener(game.StartGame);
            settingsButton.onClick.AddListener(game.OpenSettings);
            quitButton.onClick.AddListener(game.QuitGame);
            applyButton.onClick.AddListener(() => game.ApplySettings(sensitivity.value, volume.value));
            cancelButton.onClick.AddListener(game.CancelSettings);

            sensitivity.minValue = GameSettings.MinSensitivity;
            sensitivity.maxValue = GameSettings.MaxSensitivity;
            sensitivity.onValueChanged.AddListener(_ => RefreshValues());
            volume.onValueChanged.AddListener(_ => RefreshValues());
        }

        public void SetContinueAvailable(bool available)
        {
            continueButton.gameObject.SetActive(available);
            if (available)
                continueButton.Select();
        }

        // 설정에서 돌아오면 키보드 선택 위치를 유지한다
        public void ShowTitle()
        {
            bool returning = settingsPanel.activeSelf;
            settingsPanel.SetActive(false);
            titlePanel.SetActive(true);
            (returning ? settingsButton : startButton).Select();
        }

        public void ShowSettings(GameSettings settings)
        {
            titlePanel.SetActive(false);
            settingsPanel.SetActive(true);
            sensitivity.SetValueWithoutNotify(settings.Sensitivity);
            volume.SetValueWithoutNotify(settings.Volume);
            RefreshValues();
            sensitivity.Select();
        }

        private void RefreshValues()
        {
            sensitivityValue.text = $"{sensitivity.value:0.00}x";
            volumeValue.text = $"{Mathf.RoundToInt(volume.value * 100f)}%";
        }
    }
}
