using System;

namespace Blackout.Players
{
    // 한 장비의 선택 모드와 두 자원의 보유량을 관리한다
    public sealed class EquipmentState
    {
        public const int MaxAmmo = 20;
        public const int MaxPower = 3;
        public const int BasicPulseCost = 1;

        public WeaponMode Mode { get; private set; } = WeaponMode.Normal;
        public int Ammo { get; private set; } = 10;
        public int Power { get; private set; } = 2;

        public event Action Changed;
        public event Action<WeaponMode> ModeChanged;

        // 자원은 그대로 두고 선택한 모드만 바꾼다
        public void ToggleMode()
        {
            Mode = Mode == WeaponMode.Normal ? WeaponMode.Pulse : WeaponMode.Normal;
            ModeChanged?.Invoke(Mode);
            Changed?.Invoke();
        }

        // 일반탄을 한도까지 더하고 실제로 받은 수량을 반환한다
        public int AddAmmo(int amount)
        {
            int added = Math.Min(amount, MaxAmmo - Ammo);
            if (added <= 0)
                return 0;

            Ammo += added;
            Changed?.Invoke();
            return added;
        }

        // 전력을 한도까지 더하고 실제로 받은 칸 수를 반환한다
        public int AddPower(int amount)
        {
            int added = Math.Min(amount, MaxPower - Power);
            if (added <= 0)
                return 0;

            Power += added;
            Changed?.Invoke();
            return added;
        }

        // 기본 공격이 확정될 때 선택한 자원만 차감한다. 부족하면 값을 유지하고 false를 반환한다
        public bool TrySpendBasicCost()
        {
            if (Mode == WeaponMode.Normal)
            {
                if (Ammo == 0)
                    return false;

                Ammo--;
            }
            else
            {
                if (Power < BasicPulseCost)
                    return false;

                Power -= BasicPulseCost;
            }

            Changed?.Invoke();
            return true;
        }
    }
}
