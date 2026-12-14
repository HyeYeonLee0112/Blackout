using System.Collections.Generic;
using Blackout.Core;
using UnityEngine;

namespace Blackout.Interactions
{
    // 조준한 대상과 입력을 연결하고 한 번 누른 키로 한 가지 행동만 실행한다
    [DisallowMultipleComponent]
    public sealed class PlayerInteraction : MonoBehaviour
    {
        // 이 시간을 넘겨 회수를 시도하다가 일찍 놓은 입력은 주입으로 처리하지 않는다
        private const double TapSeconds = 0.25;

        [SerializeField] private Camera viewCamera;
        [SerializeField, Min(0f)] private float interactionDistance = 2f;
        [SerializeField, Min(0f)] private float remainsDistance = 1f;

        private readonly List<ResidualPower> _remains = new List<ResidualPower>();
        private readonly SurfaceQuery _surface = new SurfaceQuery();
        private PowerSocket _tapSocket;
        private FreightLift _lift;
        private InteractionInfo _heldAction;
        private double _holdStartedAt;
        private bool _pressConsumed;

        public IInteractable CurrentTarget { get; private set; }
        public bool IsHolding => _heldAction.HoldDuration > 0f;
        public float HoldProgress { get; private set; }

        private void Awake()
        {
            if (viewCamera == null)
            {
                Debug.LogError("PlayerInteraction의 View Camera에 1인칭 카메라를 연결하세요.", this);
                enabled = false;
            }
        }

        private void OnDisable()
        {
            ResetInteraction();
        }

        // 쓰러진 적의 회수 지점을 등록한다. 살아 있는 적은 근접 탐색 대상에 포함하지 않는다
        internal void RegisterRemains(ResidualPower remains)
        {
            _remains.Add(remains);
        }

        // L1이 초기화될 때 승강판과 양쪽 호출 위치에서 사용할 대상을 연결한다
        internal void RegisterLift(FreightLift lift)
        {
            _lift = lift;
        }

        // 조준한 시설과 수색 대상을 우선하고 다른 대상이 없을 때 가까운 잔해와 승강기를 선택한다
        internal void RefreshTarget()
        {
            Transform view = viewCamera.transform;
            Vector3 end = view.position + view.forward * interactionDistance;
            bool hitSurface = _surface.TryFind(transform, view.position, end, out RaycastHit hit);
            IInteractable target = hitSurface ? hit.collider.GetComponentInParent<IInteractable>() : null;
            if (!IsTargetActive(target) || target is ResidualPower)
                target = FindNearbyRemains();

            if (target == null && IsTargetActive(_lift))
            {
                if (_lift.IsInReach())
                    target = _lift;
            }

            if (target == null)
            {
                ClearTarget();
                return;
            }

            if (CurrentTarget != target)
            {
                CancelHold();
                CurrentTarget = target;
            }
        }

        // 누른 대상에서만 입력을 마무리하고 이미 소비한 키는 다시 누르기 전까지 무시한다
        internal void HandleInput(bool isPressed, bool isHeld, double currentTime)
        {
            if (isPressed && !_pressConsumed)
            {
                _pressConsumed = isHeld;
                BeginInteraction(currentTime);
                if (!isHeld)
                    FinishPress(currentTime);
                return;
            }

            if (!isHeld)
            {
                if (_pressConsumed)
                    FinishPress(currentTime);
                return;
            }

            if (IsHolding)
                UpdateHold(currentTime);
        }

        // 키를 놓은 프레임에 회수 시간이 끝났다면 회수를 우선하고 짧은 입력만 주입한다
        private void FinishPress(double currentTime)
        {
            _pressConsumed = false;
            double elapsed = currentTime - _holdStartedAt;
            if (IsHolding && elapsed >= _heldAction.HoldDuration)
            {
                UpdateHold(currentTime);
                return;
            }

            PowerSocket socket = _tapSocket;
            CancelHold();
            if (socket != null && elapsed <= TapSeconds)
                socket.TrySupply();
        }

        // 입력이 차단된 동안 키를 놓을 수 있으므로 복귀 후에는 새 누름만 받는다
        internal void ResetInteraction()
        {
            _pressConsumed = false;
            ClearTarget();
        }

        // 실행 직후 대상이 사라지거나 행동이 바뀌면 화면에도 현재 상태를 전달한다
        internal InteractionInfo GetCurrentInfo()
        {
            if (!IsTargetActive(CurrentTarget))
                return default;

            if (!IsHolding && CurrentTarget is PowerSocket socket)
                return socket.GetPrompt();

            return CurrentTarget.GetInteractionInfo();
        }

        // 발밑 기준으로 가장 가까운 잔해를 고른다. 회수 중에는 범위 안의 기존 대상을 유지한다
        private ResidualPower FindNearbyRemains()
        {
            const float checkHeight = 0.35f;
            Vector3 offset = Vector3.up * checkHeight;
            float nearest = remainsDistance * remainsDistance;
            ResidualPower result = null;
            for (int i = _remains.Count - 1; i >= 0; i--)
            {
                ResidualPower remains = _remains[i];
                if (remains == null || !remains.isActiveAndEnabled)
                {
                    _remains.RemoveAt(i);
                    continue;
                }

                if (IsHolding && !ReferenceEquals(CurrentTarget, remains))
                    continue;

                float distance = (transform.position - remains.Position).sqrMagnitude;
                if (distance > nearest)
                    continue;

                if (_surface.TryFind(transform, transform.position + offset, remains.Position + offset, out _))
                    continue;

                nearest = distance;
                result = remains;
            }

            return result;
        }

        private void ClearTarget()
        {
            CancelHold();
            CurrentTarget = null;
        }

        // 누른 시점에 가능한 동작만 기억하고 수색과 잔여 전력 회수는 유지 시간을 확인한다
        private void BeginInteraction(double currentTime)
        {
            if (CurrentTarget == null)
                return;

            _holdStartedAt = currentTime;
            if (CurrentTarget is PowerSocket socket && socket.GetSupplyInfo().CanInteract)
                _tapSocket = socket;

            InteractionInfo info = CurrentTarget.GetInteractionInfo();
            if (!info.CanInteract)
                return;

            if (info.HoldDuration == 0f)
            {
                ExecuteInteraction();
                return;
            }

            _heldAction = info;
        }

        // 누르는 동안 같은 대상의 행동이 바뀌어도 새 행동을 대신 실행하지 않는다
        private void UpdateHold(double currentTime)
        {
            InteractionInfo info = CurrentTarget.GetInteractionInfo();
            bool isSameAction = info.ActionName == _heldAction.ActionName
                && info.HoldDuration == _heldAction.HoldDuration;
            if (!info.CanInteract || !isSameAction)
            {
                CancelHold();
                return;
            }

            double elapsed = currentTime - _holdStartedAt;
            HoldProgress = Mathf.Clamp01((float)(elapsed / _heldAction.HoldDuration));
            if (elapsed < _heldAction.HoldDuration)
                return;

            ExecuteInteraction();
        }

        private void ExecuteInteraction()
        {
            CancelHold();
            CurrentTarget.TryInteract(out _);

            // 획득과 동시에 사라지는 대상은 다음 프레임까지 선택을 남기지 않는다
            if (!IsTargetActive(CurrentTarget))
            {
                ClearTarget();
            }
        }

        private static bool IsTargetActive(IInteractable target)
        {
            Behaviour behaviour = target as Behaviour;
            return behaviour != null && behaviour.isActiveAndEnabled;
        }

        // 시선 이탈이나 입력 중단 뒤에 키를 놓아도 주입과 회수가 발생하지 않게 한다
        private void CancelHold()
        {
            _tapSocket = null;
            _heldAction = default;
            HoldProgress = 0f;
        }
    }
}
