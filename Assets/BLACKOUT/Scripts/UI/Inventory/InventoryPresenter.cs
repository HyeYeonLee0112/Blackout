using Blackout.Players;
using TMPro;
using UnityEngine;

namespace Blackout.UI
{
    // Tab으로 보유량을 펼치고 수색 완료 시 이번 획득량만 잠시 표시한다
    [DisallowMultipleComponent]
    public sealed class InventoryPresenter : MonoBehaviour
    {
        private const float DisplaySeconds = 2.4f;
        private const float FadeSeconds = 0.25f;

        [SerializeField] private Player player;
        [SerializeField] private GameObject panel;
        [SerializeField] private TMP_Text[] counts;
        [SerializeField] private CanvasGroup notice;
        [SerializeField] private TMP_Text rewards;

        private float _hideAt;

        // 수색 알림을 받기 전에 빈 보관함을 포함한 현재 수량을 표시한다
        private void OnEnable()
        {
            if (player == null)
                return;

            player.Inventory.Collected += ShowLoot;
            RefreshCounts();
        }

        // 재시작이나 HUD 비활성화 후에 이전 이벤트가 중복 호출되지 않도록 한다
        private void OnDisable()
        {
            if (player != null)
                player.Inventory.Collected -= ShowLoot;

            _hideAt = 0f;
            notice.gameObject.SetActive(false);
            panel.SetActive(false);
        }

        // 입력 처리 후 패널을 전환하고 일시정지 중에는 알림 시간을 유지한다
        private void LateUpdate()
        {
            if (player == null)
                return;

            bool show = player.IsInventoryOpen && !player.IsDead;
            if (panel.activeSelf != show)
                panel.SetActive(show);

            if (!notice.gameObject.activeSelf)
                return;

            float remaining = _hideAt - Time.time;
            notice.alpha = Mathf.Clamp01(remaining / FadeSeconds);
            if (remaining <= 0f || player.IsDead)
                notice.gameObject.SetActive(false);
        }

        // Inspector에서 금속, 보강, 탄약 부품, 배선, 공구 순서로 연결한다
        private void RefreshCounts()
        {
            MaterialBundle stock = player.Inventory.Stock;
            counts[0].text = stock.Metal.ToString();
            counts[1].text = stock.Fabric.ToString();
            counts[2].text = stock.AmmoParts.ToString();
            counts[3].text = stock.Wire.ToString();
            counts[4].text = stock.Tool.ToString();
        }

        // loot에 포함된 양수 항목만 표시하고 열려 있는 보관함도 즉시 갱신한다
        private void ShowLoot(MaterialBundle loot)
        {
            RefreshCounts();
            string text = "";
            if (loot.Metal > 0) text += $"금속 부품  +{loot.Metal}\n";
            if (loot.Fabric > 0) text += $"보강 소재  +{loot.Fabric}\n";
            if (loot.AmmoParts > 0) text += $"탄약 부품  +{loot.AmmoParts}\n";
            if (loot.Wire > 0) text += $"배선  +{loot.Wire}\n";
            if (loot.Tool > 0) text += "범용 공구  +1\n";

            rewards.text = text.TrimEnd();
            _hideAt = Time.time + DisplaySeconds;
            notice.alpha = 1f;
            notice.gameObject.SetActive(true);
        }
    }
}
