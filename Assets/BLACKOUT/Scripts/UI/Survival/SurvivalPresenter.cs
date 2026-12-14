using Blackout.Players;
using UnityEngine;

namespace Blackout.UI
{
    // 플레이어의 실제 내구도를 HUD의 백분율과 실패 표시로 변환한다
    [DisallowMultipleComponent]
    public sealed class SurvivalPresenter : MonoBehaviour
    {
        [SerializeField] private Player player;
        [SerializeField] private SurvivalView view;

        [SerializeField] private CheckpointView checkpoint;

        private void Awake()
        {
            if (player != null && player.Game != null)
                checkpoint.Bind(player.Game);
        }

        // HUD만 미리 볼 때는 프리팹의 표시를 유지하고 씬에서는 현재 상태부터 반영한다
        private void OnEnable()
        {
            if (player == null)
                return;

            player.CheckpointNotice += checkpoint.ShowNotice;
            player.DurabilityChanged += Refresh;
            Refresh(0);
        }

        // 화면을 다시 열어도 한 번의 피해에 효과가 중복되지 않도록 구독을 해제한다
        private void OnDisable()
        {
            if (player == null)
                return;

            player.CheckpointNotice -= checkpoint.ShowNotice;
            player.DurabilityChanged -= Refresh;
        }

        // 변화량이 0이면 최초 표시이므로 피격이나 수리 효과를 재생하지 않는다
        private void Refresh(int delta)
        {
            float ratio = (float)player.Durability / player.MaxDurability;
            // 내구도가 조금이라도 남아 있으면 0%로 보이지 않도록 정수로 올림한다
            int percent = (int)((100L * player.Durability + player.MaxDurability - 1) / player.MaxDurability);
            view.Show(percent, ratio, delta);
        }
    }
}
