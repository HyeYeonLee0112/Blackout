using Blackout.Core;
using UnityEngine;

namespace Blackout.Interactions
{
    [DisallowMultipleComponent]
    public sealed class PlayerInteraction : MonoBehaviour
    {
        [SerializeField] private Camera viewCamera;
        [SerializeField, Min(0f)] private float interactionDistance = 2f;

        private readonly SurfaceQuery _surface = new SurfaceQuery();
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

        // 벽이나 소품에 가려진 대상이 선택되지 않도록 가장 가까운 충돌만 확인한다
        internal void RefreshTarget()
        {
            Transform view = viewCamera.transform;
            // 바닥의 보상을 내려다볼 때 카메라 바로 앞에 있는 플레이어 몸은 제외한다
            Vector3 end = view.position + view.forward * interactionDistance;
            bool hitSurface = _surface.TryFind(transform, view.position, end, out RaycastHit hit);
            if (!hitSurface)
            {
                ClearTarget();
                return;
            }

            // 손잡이처럼 자식 오브젝트에 충돌 영역을 둔 대상도 찾는다
            IInteractable target = hit.collider.GetComponentInParent<IInteractable>();
            if (!IsTargetActive(target))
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

        // 대상이 바뀌거나 실행에 실패해도 같은 키 입력을 다음 행동에 재사용하지 않는다
        internal void HandleInput(bool isPressed, bool isHeld, double currentTime)
        {
            if (isPressed && !_pressConsumed)
            {
                _pressConsumed = isHeld;
                BeginInteraction(currentTime, isHeld);
                return;
            }

            if (!isHeld)
            {
                _pressConsumed = false;
                CancelHold();
                return;
            }

            if (IsHolding)
            {
                UpdateHold(currentTime);
            }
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

            return CurrentTarget.GetInteractionInfo();
        }

        private void ClearTarget()
        {
            CancelHold();
            CurrentTarget = null;
        }

        private void BeginInteraction(double currentTime, bool isHeld)
        {
            if (CurrentTarget == null)
                return;

            InteractionInfo info = CurrentTarget.GetInteractionInfo();
            if (!info.CanInteract)
                return;

            if (info.HoldDuration == 0f)
            {
                ExecuteInteraction();
                return;
            }

            if (!isHeld)
                return;

            _heldAction = info;
            _holdStartedAt = currentTime;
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

        private void CancelHold()
        {
            _heldAction = default;
            HoldProgress = 0f;
        }
    }
}
