using Blackout.Environment;
using Blackout.Players;
using UnityEngine;
using UnityEngine.AI;

namespace Blackout.Interactions
{
    // 보안 소켓의 E키 입력으로 장비와 시설 사이에서 전력 한 칸을 주고받는다
    [DisallowMultipleComponent]
    [RequireComponent(typeof(FacilityPower))]
    public sealed class SecurityGateSocket : MonoBehaviour, IInteractable
    {
        [SerializeField] private Player player;
        [SerializeField] private BlackoutSecurityGatePreview gate;
        [SerializeField] private NavMeshObstacle passage;
        [SerializeField] private AudioSource motor;

        private FacilityPower _power;

        // 소켓과 같은 오브젝트에 있는 전력 저장소를 한 번만 찾는다
        private void Awake()
        {
            _power = GetComponent<FacilityPower>();
        }

        // 편집기 미리보기와 관계없이 현재 보관량을 적용하고 이후 변경을 구독한다
        private void OnEnable()
        {
            gate.SetPowered(_power.IsPowered);
            passage.enabled = !gate.IsOpen;
            _power.Changed += ApplyPower;
        }

        // 소켓을 다시 활성화할 때 문 동작과 효과음이 중복되지 않도록 구독을 해제한다
        private void OnDisable()
        {
            _power.Changed -= ApplyPower;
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
            EquipmentState equipment = player.Equipment;
            if (_power.IsPowered)
                return new InteractionInfo("전력 회수", blockedReason: _power.GetRecoveryBlockReason(equipment));

            return new InteractionInfo("전력 주입", blockedReason: _power.GetSupplyBlockReason(equipment));
        }

        // 전력 한 칸을 옮기고 실패하면 false와 함께 실행을 막은 이유를 전달한다
        public bool TryInteract(out string failureReason)
        {
            EquipmentState equipment = player.Equipment;
            bool transferred = _power.IsPowered ? _power.TryRecover(equipment) : _power.TrySupply(equipment);
            failureReason = transferred ? null : GetInteractionInfo().BlockedReason;
            return transferred;
        }

        // 실제로 전력이 이동했을 때만 문과 연동 시설을 전환하고 개폐음을 재생한다
        private void ApplyPower()
        {
            gate.SetPowered(_power.IsPowered);
            passage.enabled = true;
            motor.Play();
        }
    }
}
