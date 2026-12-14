using System.Collections.Generic;
using System.Text;
using Blackout.Dialogue;

namespace Blackout.UI
{
    internal static class ControlHintProvider
    {
        public static string Format(IReadOnlyList<ControlAction> actions)
        {
            var result = new StringBuilder();
            foreach (ControlAction action in actions)
            {
                if (result.Length > 0)
                    result.Append("      ");

                result.Append(GetLabel(action));
            }
            return result.ToString();
        }

        private static string GetLabel(ControlAction action) => action switch
        {
            ControlAction.Attack => "[ LMB ] 공격",
            ControlAction.SwitchMode => "[ R ] 모드 전환",
            ControlAction.SupplyPower => "[ E ] 전력 공급",
            ControlAction.Search => "[ E 길게 ] 수색",
            ControlAction.RecoverPower => "[ E 길게 ] 전력 회수",
            ControlAction.Inventory => "[ Tab ] 인벤토리",
            ControlAction.Craft => "[ C ] 제작",
            ControlAction.UseItem => "[ E ] 사용",
            ControlAction.Move => "[ WASD ] 이동",
            ControlAction.Look => "[ 마우스 ] 시점",
            ControlAction.Jump => "[ Space ] 점프",
            _ => string.Empty
        };
    }
}
