namespace Blackout.Core
{
    // 화물역의 조작 준비 여부와 게임 진행 단계를 구분한다
    public enum GameState
    {
        Starting,
        Playing,
        Paused,
        Failed,
        Cleared,
        Restarting,
        Inventory,
        Settings,
        Quitting,
        MainMenu,
        Briefing
    }
}
