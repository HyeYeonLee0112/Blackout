namespace Blackout.Core
{
    // 피해를 수용할지 대상이 직접 결정한다
    public interface IDamageable
    {
        // 요청한 피해량에 따라 체력이 실제로 줄었을 때만 true를 반환한다
        bool TryTakeDamage(int amount);
    }
}
