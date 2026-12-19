using Blackout.Core;
using TMPro;
using UnityEngine;

namespace Blackout.UI
{
    // 진행 판정 다음에 HUD의 현재 구역과 목표를 표시한다
    [DefaultExecutionOrder(100)]
    [DisallowMultipleComponent]
    public sealed class ObjectivePresenter : MonoBehaviour
    {
        [SerializeField] private StationProgress progress;
        [SerializeField] private TMP_Text area;
        [SerializeField] private TMP_Text goal;

        private StationArea _area;
        private StationGoal _goal;
        private int _remaining;
        private bool _shown;
        private Transform _view;
        private string _direction;
        private int _distance;

        // HUD를 다시 켜면 지난 화면에 남은 값과 관계없이 한 번 갱신한다
        private void OnEnable()
        {
            _shown = false;
            _view = Camera.main != null ? Camera.main.transform : null;
        }

        // 상태가 바뀔 때만 글자와 남은 수를 다시 만든다
        private void LateUpdate()
        {
            if (progress == null)
                return;

            UpdateArea(progress.GuidanceTarget);

            bool changed = _goal != progress.Goal || _remaining != progress.Remaining;
            if (!_shown || changed)
            {
                _goal = progress.Goal;
                _remaining = progress.Remaining;
                goal.text = GetGoalLabel(_goal, _remaining);
            }
            _shown = true;
        }

        // 현재 목표 한 곳만 구역명 옆에 표시한다. 카메라를 올려다봐도 수평 거리는 일정하다
        private void UpdateArea(Vector3? target)
        {
            string direction = null;
            int meters = 0;
            if (target.HasValue && _view != null)
            {
                Vector3 offset = Vector3.ProjectOnPlane(target.Value - _view.position, Vector3.up);
                meters = Mathf.CeilToInt(offset.magnitude);
                Vector3 forward = Vector3.ProjectOnPlane(_view.forward, Vector3.up);
                float angle = Vector3.SignedAngle(forward, offset, Vector3.up);
                direction = Mathf.Abs(angle) < 30f ? "정면" :
                    Mathf.Abs(angle) > 145f ? "뒤쪽" : angle > 0f ? "오른쪽" : "왼쪽";
            }

            if (_shown && _area == progress.Area && _direction == direction && _distance == meters)
                return;

            _area = progress.Area;
            _direction = direction;
            _distance = meters;
            string label = GetAreaLabel(_area);
            area.text = direction == null ? label : $"{label}   ·   {direction} {meters}m";
        }

        // 현재 구역에 대응하는 화물역 표지판 번호와 명칭을 반환한다
        private static string GetAreaLabel(StationArea current)
        {
            return current switch
            {
                StationArea.LoadingBay => "01   /   화물 하역장",
                StationArea.Corridor => "02   /   컨테이너 통로",
                StationArea.Checkpoint => "03   /   보안 검문소",
                StationArea.Lift => "04   /   화물 승강장",
                StationArea.Tower => "05   /   중앙 관제탑",
                _ => string.Empty
            };
        }

        // 현재 목표와 대상 구역에 남은 로봇 수를 한 줄 안내로 바꾼다
        private static string GetGoalLabel(StationGoal current, int remaining)
        {
            return current switch
            {
                StationGoal.EnterCorridor => "컨테이너 통로 진입",
                StationGoal.ClearCorridor => $"로봇 제거 · {remaining}대 남음",
                StationGoal.ReachGate => "보안 검문소 진입",
                StationGoal.RecoverPower => "전력 회수",
                StationGoal.SupplyGate => "게이트 충전 · 1칸",
                StationGoal.CrossGate => "게이트 통과",
                StationGoal.ReachLift => "승강장 진입",
                StationGoal.ClearLift => $"로봇 제거 · {remaining}대 남음",
                StationGoal.FindControlRoom => "제어실 P1에서 보급",
                StationGoal.EmergencySupply => "P1 전력 보급 · E 3초",
                StationGoal.ChargeLift => $"실내 L1 충전 · {remaining}/2",
                StationGoal.ChargeAtPlatform => $"승강판에서 충전 · {remaining}/2",
                StationGoal.LeaveControlRoom => "제어실 출구로 이동",
                StationGoal.ReachPlatform => "L1 승강장으로 이동",
                StationGoal.CallLift => "L1 승강기 호출",
                StationGoal.BoardLift => "L1 승강기 탑승",
                StationGoal.LiftMoving => "L1 승강기 이동 중",
                StationGoal.AscendStairs => "점검 계단 오르기",
                StationGoal.UpperPassage => "상부 통로로 관제탑 진입",
                StationGoal.ClimbStairs => "관제탑 진입",
                StationGoal.ClearTower => $"로봇 제거 · {remaining}대 남음",
                StationGoal.PrepareGuardian => "교전에서 벗어나 안전 확보",
                StationGoal.Guard when remaining > 50 => "경비 로봇 체력 50%까지 낮추기",
                StationGoal.Guard => "경비 로봇 과열 중",
                StationGoal.Cool => $"중앙 냉각기 충전 · {remaining}/2",
                StationGoal.ResetCooler => "냉각 전력 회수 후 재주입",
                StationGoal.OpeningCore => "후면 코어 개방 중",
                StationGoal.RearCore => "후면 코어 공격",
                StationGoal.Shutdown => "경비 로봇 정지 중",
                StationGoal.ReachConsole => "송전 장치 접근",
                StationGoal.SupplyConsole => "최종 송전 · 전력 1칸 주입",
                StationGoal.Restored => "최종 송전 완료",
                _ => string.Empty
            };
        }
    }
}
