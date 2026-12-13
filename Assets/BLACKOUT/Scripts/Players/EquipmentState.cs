using System;

namespace Blackout.Players
{
    // 같은 펄스 모드에서도 실행된 공격에 따라 비용과 연출을 구분한다
    public enum AttackKind
    {
        Normal,
        Pulse,
        ChargedPulse
    }

    // 한 장비의 선택 모드와 두 자원의 보유량을 관리한다
    public sealed class EquipmentState
    {
        public const int MaxAmmo = 20;
        public const int MaxPower = 3;
        public const int BasicPulseCost = 1;
        public const int ChargedPulseCost = 2;
        public const double ChargeSeconds = 1.0;

        private double? _pulseStartTime;

        public WeaponMode Mode { get; private set; } = WeaponMode.Normal;
        public int Ammo { get; private set; } = 10;
        public int Power { get; private set; } = 2;

        public event Action Changed;
        public event Action<WeaponMode> ModeChanged;
        public event Action<AttackKind> AttackPerformed;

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

        // 게임 시간(초)을 기준으로 펄스 충전 진행률을 0부터 1까지 반환한다
        public float GetChargeProgress(double now)
        {
            if (!_pulseStartTime.HasValue)
                return 0f;

            double elapsed = now - _pulseStartTime.Value;
            return (float)Math.Clamp(elapsed / ChargeSeconds, 0d, 1d);
        }

        // 누름과 해제 입력을 게임 시간(초)으로 처리하고 펄스는 해제 시 한 번만 확정한다
        public void HandleAttackInput(bool pressed, bool released, double now)
        {
            if (Mode == WeaponMode.Normal)
            {
                if (pressed && Ammo > 0)
                {
                    Ammo--;
                    NotifyAttack(AttackKind.Normal);
                }

                return;
            }

            if (pressed && Power >= BasicPulseCost)
                _pulseStartTime = now;

            if (!released || !_pulseStartTime.HasValue)
                return;

            bool charged = now - _pulseStartTime.Value >= ChargeSeconds;
            CancelAttack();
            int cost = charged ? ChargedPulseCost : BasicPulseCost;
            if (Power < cost)
                return;

            Power -= cost;
            NotifyAttack(charged ? AttackKind.ChargedPulse : AttackKind.Pulse);
        }

        // 입력이 끊긴 뒤 버튼을 놓아도 이전 펄스가 실행되지 않도록 한다
        public void CancelAttack()
        {
            _pulseStartTime = null;
        }

        // 비용을 지불한 뒤 잔량 변경과 실제 실행한 공격 종류를 알린다
        private void NotifyAttack(AttackKind kind)
        {
            Changed?.Invoke();
            AttackPerformed?.Invoke(kind);
        }
    }
}
