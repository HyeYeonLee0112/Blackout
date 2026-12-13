namespace Blackout.Core
{
    // PlayerAttack은 피해량을 요청하고 각 대상은 체력을 변경할 수 있는지 직접 결정한다
    public interface IDamageable
    {
        // 요청한 피해량에 따라 체력이 실제로 줄었을 때만 true를 반환한다
        // 호출자는 실제 피해가 적용된 경우에만 명중 표시를 요청한다
        bool TryTakeDamage(int amount);
    }
}
