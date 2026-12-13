using Blackout.Players;
using UnityEngine;

namespace Blackout.UI
{
    // 플레이어의 장비 상태를 HUD에서 사용하는 문구와 수량으로 바꾼다
    [DisallowMultipleComponent]
    public sealed class EquipmentPresenter : MonoBehaviour
    {
        [SerializeField] private Player player;
        [SerializeField] private EquipmentView view;

        // 화물역에서 연결된 플레이어의 현재 값과 이후 변경을 표시한다
        private void OnEnable()
        {
            if (player == null)
                return;

            player.Equipment.Changed += Refresh;
            player.Equipment.BasicAttackPerformed += ShowAttack;
            Refresh();
        }

        // 화면이 닫히면 상태 변경 구독을 해제한다
        private void OnDisable()
        {
            if (player == null)
                return;

            player.Equipment.Changed -= Refresh;
            player.Equipment.BasicAttackPerformed -= ShowAttack;
        }

        // 기본 공격에 성공한 경우에만 해당 모드의 잔량을 강조한다
        private void ShowAttack(WeaponMode mode)
        {
            view.HighlightAmount(mode == WeaponMode.Pulse);
        }

        // 선택 모드의 잔량을 표시하고 시설과 공유하는 전력 칸은 항상 갱신한다
        private void Refresh()
        {
            EquipmentState state = player.Equipment;
            if (state.Mode == WeaponMode.Normal)
                view.Show("일반", state.Ammo, "발", state.Power);
            else
                view.Show("펄스", state.Power, "칸", state.Power);
        }
    }
}
