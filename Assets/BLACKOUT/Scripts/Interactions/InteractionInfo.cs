namespace Blackout.Interactions
{
    // 현재 대상이 제공하는 행동 하나의 안내 정보다. 누르기 진행도는 플레이어가 관리한다
    public readonly struct InteractionInfo
    {
        public string ActionName { get; }
        public float HoldDuration { get; }
        public string BlockedReason { get; }

        // 행동이 없거나 실행을 막는 이유가 있으면 요청을 받지 않는다
        public bool CanInteract => !string.IsNullOrWhiteSpace(ActionName)
            && string.IsNullOrWhiteSpace(BlockedReason);

        // holdDuration은 초 단위이며 0이면 누르는 즉시 실행한다
        public InteractionInfo(string actionName, float holdDuration = 0f, string blockedReason = null)
        {
            ActionName = actionName;
            HoldDuration = holdDuration > 0f ? holdDuration : 0f;
            BlockedReason = blockedReason;
        }
    }
}
