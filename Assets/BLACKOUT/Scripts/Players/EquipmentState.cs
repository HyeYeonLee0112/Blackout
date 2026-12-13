using System;

namespace Blackout.Players
{
    // 한 장비의 선택 모드와 두 자원의 보유량을 관리한다
    public sealed class EquipmentState
    {
        public const int MaxAmmo = 20;
        public const int MaxPower = 3;
        public const int BasicPulseCost = 1;

        private bool _pulsePending;

        public WeaponMode Mode { get; private set; } = WeaponMode.Normal;
        public int Ammo { get; private set; } = 10;
        public int Power { get; private set; } = 2;

        public event Action Changed;
        public event Action<WeaponMode> ModeChanged;
        public event Action<WeaponMode> BasicAttackPerformed;

        // 자원은 그대로 두고 선택한 모드만 바꾼다
        public void ToggleMode()
        {
            CancelAttack();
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

        // 일반 모드는 누른 순간, 펄스는 같은 모드에서 눌렀다가 놓은 순간 한 번만 실행한다
        public void HandleAttackInput(bool pressed, bool released)
        {
            if (Mode == WeaponMode.Normal)
            {
                if (pressed)
                    PerformBasicAttack();

                return;
            }

            if (pressed)
                _pulsePending = Power >= BasicPulseCost;

            if (!released || !_pulsePending)
                return;

            _pulsePending = false;
            PerformBasicAttack();
        }

        // 입력이 끊긴 뒤 버튼을 놓아도 이전 펄스가 실행되지 않도록 한다
        public void CancelAttack()
        {
            _pulsePending = false;
        }

        // 자원이 충분할 때만 비용을 차감하고 실제 실행한 모드를 알린다
        private void PerformBasicAttack()
        {
            WeaponMode mode = Mode;
            if (mode == WeaponMode.Normal)
            {
                if (Ammo == 0)
                    return;

                Ammo--;
            }
            else
            {
                if (Power < BasicPulseCost)
                    return;

                Power -= BasicPulseCost;
            }

            Changed?.Invoke();
            BasicAttackPerformed?.Invoke(mode);
        }
    }
}
