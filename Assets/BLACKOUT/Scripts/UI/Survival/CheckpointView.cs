using Blackout.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Blackout.UI
{
    // 저장 알림과 실패 화면은 같은 구역 이름을 사용한다
    public sealed class CheckpointView : MonoBehaviour
    {
        [SerializeField] private GameObject notice;
        [SerializeField] private TMP_Text message;
        [SerializeField] private TMP_Text location;
        [SerializeField] private GameObject failure;
        [SerializeField] private TMP_Text lastLocation;
        [SerializeField] private Button retryButton;
        [SerializeField] private Button freshButton;

        private GameManager _game;
        private float _hideAt;

        internal void Bind(GameManager game)
        {
            _game = game;
            retryButton.onClick.AddListener(game.Restart);
            freshButton.onClick.AddListener(game.RestartFromBeginning);
            game.StateChanged += OnStateChanged;
        }

        private void OnDestroy()
        {
            if (_game != null)
                _game.StateChanged -= OnStateChanged;
        }

        // 일시정지 중에는 알림의 남은 시간을 유지한다
        internal void ShowNotice(string status, StationArea area)
        {
            message.text = status;
            location.text = AreaName(area);
            _hideAt = Time.time + 2.5f;
            notice.SetActive(true);
        }

        private void Update()
        {
            if (notice.activeSelf && Time.time >= _hideAt)
                notice.SetActive(false);
        }

        // R 키는 항상 첫 번째 선택지와 같은 동작을 한다
        private void OnStateChanged(GameState state)
        {
            if (state != GameState.Failed)
                return;

            notice.SetActive(false);
            StationArea? area = _game.Checkpoint?.LastArea;
            lastLocation.text = area.HasValue
                ? $"마지막 체크포인트   /   {AreaName(area.Value)}"
                : "저장된 체크포인트 없음";
            retryButton.gameObject.SetActive(area.HasValue);
            failure.SetActive(true);
            (area.HasValue ? retryButton : freshButton).Select();
        }

        private static string AreaName(StationArea area) => area switch
        {
            StationArea.LoadingBay => "화물 하역장",
            StationArea.Corridor => "컨테이너 통로",
            StationArea.Checkpoint => "보안 검문소",
            StationArea.Lift => "화물 승강장",
            StationArea.Tower => "중앙 관제탑",
            _ => string.Empty
        };
    }
}
