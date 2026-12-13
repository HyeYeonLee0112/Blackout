namespace Blackout.Interactions
{
    public interface IInteractable
    {
        // 조준 중 반복해서 조회하므로 대상의 상태를 바꾸거나 보상을 추첨하지 않는다
        InteractionInfo GetInteractionInfo();

        // 즉시 입력 또는 길게 누르기가 완료되면 실행 조건을 다시 확인하고 실패 시 이유를 돌려준다
        bool TryInteract(out string failureReason);
    }
}
