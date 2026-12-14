using Blackout.UI;
using UnityEngine;

namespace Blackout.Environment
{
    // 편집기와 실제 플레이에서 같은 문짝과 회로 표시를 사용한다
    [DisallowMultipleComponent]
    public sealed class BlackoutSecurityGatePreview : MonoBehaviour
    {
        private const float OpenOffset = 3.05f;
        private const float TravelSeconds = 0.8f;

        [SerializeField] private Transform southDoor;
        [SerializeField] private Transform northDoor;
        [SerializeField] private GameObject lockedIndicators;
        [SerializeField] private GameObject poweredIndicators;
        [SerializeField] private GameObject turretActiveIndicators;
        [SerializeField] private PowerPanel socketPanel;
        [SerializeField] private bool powered;

        private float _progress;
        private bool _keepPassageOpen;

        public bool Powered => powered;
        public bool IsOpen => ShouldOpen && _progress >= 1f;
        private bool ShouldOpen => powered || _keepPassageOpen;

        // 편집기에서 문짝이나 표시를 수정하면 정지 화면에도 현재 상태를 반영한다
        private void OnValidate()
        {
            if (!Application.isPlaying)
                SetPowered(powered);
        }

        // 전력 회수 시 현재 위치에서 반대로 움직이며 게임 시간이 멈추면 이동도 멈춘다
        private void Update()
        {
            float target = ShouldOpen ? 1f : 0f;
            if (_progress == target)
                return;

            _progress = Mathf.MoveTowards(_progress, target, Time.deltaTime / TravelSeconds);
            PositionDoors();
        }

        // 환경 제작 도구에서 남북 문짝과 잠금, 통전, 포탑 표시를 연결한다
        public void Configure(Transform south, Transform north, GameObject locked, GameObject live, GameObject turret)
        {
            southDoor = south;
            northDoor = north;
            lockedIndicators = locked;
            poweredIndicators = live;
            turretActiveIndicators = turret;
            SetPowered(false);
        }

        // 편집기에서 잠금 상태를 확인한다
        [ContextMenu("Preview / Blackout (closed, turret off)")]
        public void PreviewBlackout() => SetPowered(false);

        // 편집기에서 개방 상태를 확인한다
        [ContextMenu("Preview / Powered (open, turret on)")]
        public void PreviewPowered() => SetPowered(true);

        // 첫 통과 후 이번 플레이가 끝날 때까지 문을 열어 둔다
        public void KeepPassageOpen()
        {
            _keepPassageOpen = true;
        }

        // 재시도 직후 문과 통로 충돌 상태가 같은 프레임에 일치해야 한다
        public void Restore(bool hasPower, bool passed)
        {
            _keepPassageOpen = passed;
            SetPowered(hasPower);
            _progress = ShouldOpen ? 1f : 0f;
            PositionDoors();
        }

        // value는 회로의 전력 상태다. 문의 잠금 표시는 통과 여부도 반영한다
        public void SetPowered(bool value)
        {
            if (socketPanel) socketPanel.SetPowered(value);
            powered = value;
            if (lockedIndicators) lockedIndicators.SetActive(!ShouldOpen);
            if (poweredIndicators) poweredIndicators.SetActive(powered);
            if (turretActiveIndicators) turretActiveIndicators.SetActive(powered);

            if (!Application.isPlaying)
            {
                _progress = powered ? 1f : 0f;
                PositionDoors();
            }
        }

        // 양쪽 문짝은 게이트 중심을 기준으로 같은 거리만큼 반대 방향으로 이동한다
        private void PositionDoors()
        {
            float offset = Mathf.SmoothStep(0f, OpenOffset, _progress);
            if (southDoor) southDoor.localPosition = Vector3.back * offset;
            if (northDoor) northDoor.localPosition = Vector3.forward * offset;
        }
    }
}
