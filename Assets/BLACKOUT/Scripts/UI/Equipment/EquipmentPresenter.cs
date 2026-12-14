using Blackout.Players;
using UnityEngine;

namespace Blackout.UI
{
    // EquipmentState의 자원 정보와 PlayerAttack의 판정 결과를 EquipmentView에 전달한다
    [DisallowMultipleComponent]
    public sealed class EquipmentPresenter : MonoBehaviour
    {
        [SerializeField] private Player player;
        [SerializeField] private EquipmentView view;

        // 구독한 판정 컴포넌트를 기억해 화면을 닫을 때 같은 대상에서 구독을 해제한다
        private PlayerAttack _attack;

        // 화물역에서 연결된 플레이어의 현재 값과 이후 변경을 표시한다
        private void OnEnable()
        {
            if (player == null)
                return;

            // 플레이어 카메라가 아직 비활성 상태여도 판정 결과를 받을 수 있게 자식까지 찾는다
            _attack = player.GetComponentInChildren<PlayerAttack>(true);
            if (_attack != null)
                _attack.Resolved += ShowResult;

            // 자원 부족 시에는 잔량이 변하지 않으므로 별도 알림으로 안내를 표시한다
            player.Equipment.ResourceShortage += ShowShortage;
            player.Equipment.Changed += Refresh;
            player.CheckpointNotice += ShowCheckpoint;
            player.Equipment.AttackPerformed += ShowAttack;
            Refresh();
        }

        // 화면이 닫히면 상태 변경 구독을 해제한다
        private void OnDisable()
        {
            if (player == null)
                return;

            if (_attack != null)
                _attack.Resolved -= ShowResult;

            player.Equipment.ResourceShortage -= ShowShortage;
            player.Equipment.Changed -= Refresh;
            player.CheckpointNotice -= ShowCheckpoint;
            player.Equipment.AttackPerformed -= ShowAttack;
        }

        // 입력 처리 후 현재 충전 진행률과 전력 부족 여부를 화면에 반영한다
        private void LateUpdate()
        {
            if (player == null)
                return;

            EquipmentState state = player.Equipment;
            // 잔량이 그대로여도 누른 시간은 매 프레임 바뀌므로 입력 처리가 끝난 뒤 조회한다
            float progress = state.GetChargeProgress(Time.timeAsDouble);
            view.ShowCharge(progress, state.Power >= EquipmentState.ChargedPulseCost);
        }

        private void ShowCheckpoint(string message) => view.ShowNotice(message, false);

        // 비용을 사용한 공격의 잔량을 강조한다
        private void ShowAttack(AttackKind kind)
        {
            if (kind == AttackKind.Normal)
                view.HighlightAmount();
        }

        // 연출의 위치와 무관하게 실제 피해와 전용 문 개방만 성공으로 표시한다
        private void ShowResult(AttackKind kind, Vector3 start, Vector3 end, AttackResult result)
        {
            // 자원 소모만으로는 명중을 알 수 없다. 피해나 개방이 확정되지 않으면 성공 표시를 생략한다
            if (result == AttackResult.Damaged)
                view.ShowHit();
            else if (result == AttackResult.DoorOpened)
                view.ShowNotice("문 개방", false);
        }

        // 실행하지 못한 동작에 맞춰 부족한 자원과 필요한 전력 칸 수를 안내한다
        private void ShowShortage(AttackKind kind)
        {
            // 전력이 없어 충전을 시작할 수 없으면 최소 비용을, 충전 후 부족하면 문 개방 비용을 표시한다
            string message = kind switch
            {
                AttackKind.Normal => "일반탄 부족",
                AttackKind.ChargedPulse => $"전력 부족 · 개방 {EquipmentState.ChargedPulseCost}칸 필요",
                _ => $"전력 부족 · 최소 {EquipmentState.BasicPulseCost}칸 필요"
            };
            view.ShowNotice(message, true);
        }

        // 선택 모드의 잔량을 표시하고 시설과 공유하는 전력 칸은 항상 갱신한다
        private void Refresh()
        {
            EquipmentState state = player.Equipment;
            view.Show(state.Mode == WeaponMode.Pulse, state.Ammo, EquipmentState.MaxAmmo, state.Power);
        }
    }
}
