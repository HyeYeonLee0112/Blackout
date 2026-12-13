using Blackout.Environment;
using UnityEngine;
using UnityEngine.AI;

namespace Blackout.Interactions
{
    // 시설 전력 변경에 맞춰 보안문의 동작과 통행 가능 여부를 갱신한다
    [DisallowMultipleComponent]
    [RequireComponent(typeof(FacilityPower))]
    public sealed class SecurityGateSocket : MonoBehaviour
    {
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

        // 실제로 전력이 이동했을 때만 문과 연동 시설을 전환하고 개폐음을 재생한다
        private void ApplyPower()
        {
            gate.SetPowered(_power.IsPowered);
            passage.enabled = true;
            motor.Play();
        }
    }
}
