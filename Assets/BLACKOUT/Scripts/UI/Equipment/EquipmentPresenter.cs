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
            player.Equipment.AttackPerformed += ShowAttack;
            Refresh();
        }

        // 화면이 닫히면 상태 변경 구독을 해제한다
        private void OnDisable()
        {
            if (player == null)
                return;

            player.Equipment.Changed -= Refresh;
            player.Equipment.AttackPerformed -= ShowAttack;
        }

        // 입력 처리 후 현재 충전률과 전력 부족 여부를 화면에 반영한다
        private void LateUpdate()
        {
            if (player == null)
                return;

            EquipmentState state = player.Equipment;
            float progress = state.GetChargeProgress(Time.timeAsDouble);
            view.ShowCharge(progress, state.Power >= EquipmentState.ChargedPulseCost);
        }

        // 비용을 사용한 공격의 잔량을 강조한다
        private void ShowAttack(AttackKind kind)
        {
            view.HighlightAmount(kind != AttackKind.Normal);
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
