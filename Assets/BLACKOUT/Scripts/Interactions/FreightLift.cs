using Blackout.Players;
using UnityEngine;

namespace Blackout.Interactions
{
    // L1 제어반이 완충되면 승강장 양쪽에서 호출하거나 탑승한 채 반대 층으로 이동한다
    [DisallowMultipleComponent]
    [RequireComponent(typeof(FacilityPower))]
    public sealed class FreightLift : MonoBehaviour, IInteractable
    {
        private const float FloorTolerance = 0.35f;
        private const float EdgeMargin = 0.55f;
        private const float CallDistance = 2f;

        [SerializeField] private BoxCollider platform;
        [SerializeField] private PlayerMovement passenger;
        [SerializeField] private TextMesh sign;
        [SerializeField] private Transform upperLanding;
        [SerializeField] private FacilityPower retiredSocket;
        [SerializeField] private FacilityPower emergencySupply;
        [SerializeField, Min(0.5f)] private float travelSeconds = 3f;

        private FacilityPower _power;
        private Player _player;
        private Vector3 _bottom;
        private Vector3 _top;
        private Vector3 _start;
        private Vector3 _destination;
        private float _elapsed;
        private bool _upper;
        private bool _riding;

        public bool IsMoving { get; private set; }
        internal bool IsUpper => _upper;
        internal FacilityPower Circuit => _power;

        // 제어실과 승강판은 같은 전력을 쓴다. 이미 넣은 전력은 다시 요구하지 않는다.
        internal bool NeedsReserve => _player.Equipment.Power < _power.Capacity - _power.Amount;
        internal Vector3 SupplyPosition => emergencySupply.transform.position;
        internal Vector3 LowerStop => _bottom;
        internal Vector3 UpperStop => upperLanding.position;
        internal Vector3 CallPoint => _bottom + Vector3.left * (platform.bounds.extents.x + EdgeMargin);

        // 이전 단자도 저장 순서에 남긴다. 보유 한도를 넘은 전력은 P1에서 나중에 돌려받는다
        internal void RefundLegacyPower(EquipmentState equipment)
        {
            int refund = retiredSocket.Amount + emergencySupply.Amount;
            if (refund == 0)
                return;

            int received = equipment.AddPower(refund);
            retiredSocket.Restore(0);
            emergencySupply.Restore(refund - received);
        }

        // 이동 중에는 저장하지 않으므로 정차 층만 복원한다
        internal void Restore(bool upper)
        {
            _upper = upper;
            platform.transform.position = upper ? _top : _bottom;
            RefreshSign();
        }

        // 승강판 윗면이 상부 정비 통로와 같은 높이에 도착하도록 정지 위치를 계산한다
        private void Awake()
        {
            _power = GetComponent<FacilityPower>();
            _player = passenger.GetComponent<Player>();
            _bottom = platform.transform.position;
            _top = _bottom + Vector3.up * (upperLanding.position.y - platform.bounds.max.y);
            passenger.GetComponent<PlayerInteraction>().RegisterLift(this);
        }

        // 제어반 전력량과 승강장 안내를 동기화한다
        private void OnEnable()
        {
            _power.Changed += RefreshSign;
            RefreshSign();
        }

        // 이동 중 비활성화되면 탑승자의 이동 제한을 풀고 목적 층에 정차한다
        private void OnDisable()
        {
            _power.Changed -= RefreshSign;
            if (IsMoving)
                Arrive();
        }

        // 게임 시간에 맞춰 가속과 감속을 적용하고 탑승자도 같은 거리만큼 이동시킨다
        private void Update()
        {
            if (!IsMoving || Time.deltaTime <= 0f)
                return;

            // 아래층에서 호출 후 승강판 밑으로 들어가면 하강을 멈춘다
            if (!_riding && _upper && IsUnderPlatform())
                return;

            _elapsed += Time.deltaTime;
            if (_elapsed >= travelSeconds)
            {
                Arrive();
                return;
            }

            float progress = Mathf.SmoothStep(0f, 1f, _elapsed / travelSeconds);
            MovePlatform(Vector3.Lerp(_start, _destination, progress));
        }

        // 탑승 중이거나 승강판 또는 호출 위치에 서 있을 때만 E키 대상으로 선택한다
        internal bool IsInReach()
        {
            if (IsMoving)
                return _riding;

            return IsOnBoard() || CanCall();
        }

        // 현재 층, 탑승 여부, 부족한 전력에 맞는 동작을 반환한다
        public InteractionInfo GetInteractionInfo()
        {
            if (IsMoving)
                return new InteractionInfo("승강기", blockedReason: "승강기 이동 중");
            if (!_power.IsPowered)
            {
                string action = $"승강기 충전 {_power.Amount}/{_power.Capacity}";
                if (NeedsReserve)
                    return new InteractionInfo(action, blockedReason: "전력 부족", hint: "제어실 P1에서 E 3초");

                return new InteractionInfo(action, blockedReason: _power.GetSupplyBlockReason(_player.Equipment),
                    hint: "E 한 번에 한 칸");
            }
            if (IsOnBoard())
                return new InteractionInfo(_upper ? "하강" : "상승");

            return CanCall() ? new InteractionInfo("승강기 호출") : default;
        }

        // 같은 층에서 탑승하거나 반대 층에서 호출한다. 출발할 수 없으면 false와 차단 사유를 반환한다
        public bool TryInteract(out string failureReason)
        {
            InteractionInfo info = GetInteractionInfo();
            failureReason = info.BlockedReason;
            if (!isActiveAndEnabled || !info.CanInteract)
                return false;

            // 마지막 칸을 넣어도 바로 출발하지 않는다. 다음 입력으로 탑승이나 호출을 확정한다.
            if (!_power.IsPowered)
            {
                if (!IsInReach())
                {
                    failureReason = "승강기에 접근하세요";
                    return false;
                }

                bool charged = _power.TrySupply(_player.Equipment);
                if (!charged)
                    failureReason = _power.GetSupplyBlockReason(_player.Equipment);
                return charged;
            }

            _riding = IsOnBoard();
            if (_riding)
                passenger.SetRiding(true);

            _start = platform.transform.position;
            _destination = _upper ? _bottom : _top;
            _elapsed = 0f;
            IsMoving = true;
            RefreshSign();
            return true;
        }

        // 승강판 가장자리와 기둥에 걸쳐 서 있을 때는 출발하지 않는다
        private bool IsOnBoard()
        {
            Bounds bounds = platform.bounds;
            Vector3 feet = passenger.transform.position;
            if (Mathf.Abs(feet.y - bounds.max.y) > FloorTolerance)
                return false;

            Vector3 delta = feet - bounds.center;
            return Mathf.Abs(delta.x) < bounds.extents.x - EdgeMargin
                && Mathf.Abs(delta.z) < bounds.extents.z - EdgeMargin;
        }

        // 하부 서쪽 출입구와 상부 연결 발판에서 빈 승강판을 부른다
        private bool CanCall()
        {
            Vector3 point = _upper ? CallPoint : upperLanding.position;
            if (_upper && passenger.transform.position.x > platform.bounds.min.x - EdgeMargin)
                return false;
            Vector3 delta = passenger.transform.position - point;
            return Mathf.Abs(delta.y) <= FloorTolerance && delta.sqrMagnitude <= CallDistance * CallDistance;
        }

        // 승강판 아래에 플레이어가 진입했는지 바닥 투영 범위로 확인한다
        private bool IsUnderPlatform()
        {
            Vector3 offset = passenger.transform.position - _bottom;
            Vector3 extent = platform.bounds.extents;
            return Mathf.Abs(offset.x) < extent.x + EdgeMargin && Mathf.Abs(offset.z) < extent.z + EdgeMargin;
        }

        // 목적 층에 정확히 맞춰 멈추고 다음 승하차를 허용한다
        private void Arrive()
        {
            MovePlatform(_destination);
            _upper = !_upper;
            IsMoving = false;
            if (_riding)
                passenger.SetRiding(false);
            _riding = false;
            RefreshSign();
        }

        // 위치는 월드 좌표이며 빈 승강판을 호출했을 때는 플레이어를 이동시키지 않는다
        private void MovePlatform(Vector3 position)
        {
            Vector3 delta = position - platform.transform.position;
            platform.transform.position = position;
            if (_riding)
                passenger.Ride(delta);
        }

        // 하부 안내판에 전력량과 현재 정차 층을 표시한다
        private void RefreshSign()
        {
            if (IsMoving)
                sign.text = "이동 중";
            else if (!_power.IsPowered)
                sign.text = $"전력  {_power.Amount} / {_power.Capacity}";
            else
                sign.text = _upper ? "2층 대기" : "1층 대기";
        }
    }
}
