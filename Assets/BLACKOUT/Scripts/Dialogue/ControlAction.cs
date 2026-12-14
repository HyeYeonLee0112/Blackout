namespace Blackout.Dialogue
{
    // 에셋에 숫자로 저장되므로 새 동작은 기존 번호를 유지한 채 추가한다.
    public enum ControlAction
    {
        Attack = 0,
        SwitchMode = 1,
        SupplyPower = 2,
        Search = 3,
        RecoverPower = 4,
        Inventory = 5,
        Craft = 6,
        UseItem = 7,
        Move = 8,
        Look = 9,
        Jump = 10
    }
}
