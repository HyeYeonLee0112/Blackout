using Blackout.Environment;
using Blackout.Players;
using UnityEngine;
using UnityEngine.AI;

namespace Blackout.Interactions
{
    // 보안 소켓의 E키 입력으로 장비와 시설 사이에서 전력 한 칸을 주고받는다
    [DisallowMultipleComponent]
    public sealed class SecurityGateSocket : MonoBehaviour, IInteractable
    {
        [SerializeField] private Player player;
        [SerializeField] private BlackoutSecurityGatePreview gate;
        [SerializeField] private NavMeshObstacle passage;
        [SerializeField] private AudioSource motor;

        // 편집기에서 통전 상태를 미리 봤더라도 새 게임은 전력이 들어 있지 않은 상태로 시작한다
        private void Awake()
        {
            gate.SetPowered(false);
            passage.enabled = true;
        }

        // 문이 열리기 전에는 추적 로봇이 닫힌 문을 통과하는 경로를 선택하지 않게 한다
        private void LateUpdate()
        {
            if (passage.enabled && gate.IsOpen)
                passage.enabled = false;
        }

        // 같은 소켓에서 전원 상태에 따라 가능한 행동과 보유량 제한 사유를 반환한다
        public InteractionInfo GetInteractionInfo()
        {
            int power = player.Equipment.Power;
            if (gate.Powered)
            {
                string reason = power >= EquipmentState.MaxPower ? "전력 가득 참" : null;
                return new InteractionInfo("전력 회수", blockedReason: reason);
            }

            string shortage = power == 0 ? "전력 부족" : null;
            return new InteractionInfo("전력 주입", blockedReason: shortage);
        }

        // 실제로 한 칸을 옮긴 경우에만 문과 연동 시설을 전환한다. 실패하면 사유를 돌려준다
        public bool TryInteract(out string failureReason)
        {
            InteractionInfo info = GetInteractionInfo();
            failureReason = info.BlockedReason;
            if (!info.CanInteract)
                return false;

            bool supply = !gate.Powered;
            bool transferred = supply ? player.Equipment.TrySupplyPower() : player.Equipment.AddPower(1) == 1;
            if (!transferred)
                return false;

            gate.SetPowered(supply);
            passage.enabled = true;
            motor.Play();
            return true;
        }
    }
}
