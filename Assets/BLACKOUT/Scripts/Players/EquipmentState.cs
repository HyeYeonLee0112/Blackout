using System;
using Blackout.Core;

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
        private const int InitialCapacity = 3;
        public const int MaxPower = 5;
        // 기본 펄스와 문 개방에 필요한 전력 칸 수를 판정과 HUD 안내에서 함께 사용한다
        public const int BasicPulseCost = 1;
        public const int ChargedPulseCost = 2;
        // 이 시간 이상 누른 뒤 놓으면 기본 펄스 대신 문 개방을 시도한다. 단위는 초다
        public const double ChargeSeconds = 1.0;

        private const int InitialPower = 2;
        private PowerStorage _power = new PowerStorage(InitialCapacity, InitialPower);
        private bool _isTransferring;

        // 게임 시간으로 기록한 누름 시각이다. null이면 해제 입력을 받아도 실행할 동작이 없다
        private double? _pulseStartTime;

        public WeaponMode Mode { get; private set; } = WeaponMode.Normal;
        public int Ammo { get; private set; } = 10;
        public int Power => _power.Amount;
        public int PowerCapacity => _power.Capacity;
        public bool CanExpandPower => PowerCapacity < MaxPower;
        public bool IsPowerFull => _power.IsFull;

        // 모드나 잔량이 바뀐 뒤 HUD가 현재 값을 다시 읽도록 알린다
        public event Action Changed;
        // 장비 발광은 잔량만 변할 때 갱신할 필요가 없어 모드 전환만 따로 알린다
        public event Action<WeaponMode> ModeChanged;
        // 자원을 차감한 동작을 알린다. 실제 명중이나 문 개방은 PlayerAttack이 별도로 판정한다
        public event Action<AttackKind> AttackPerformed;
        // 실행하지 못한 종류를 HUD에 전달한다. 자원은 차감하지 않고 판정도 요청하지 않는다
        public event Action<AttackKind> ResourceShortage;

        // 획득량을 더하지 않고 저장값으로 교체한 뒤 HUD와 발광을 갱신한다
        internal void Restore(int ammo, int power, WeaponMode mode, int capacity)
        {
            Ammo = ammo;
            // 이전 저장에는 슬롯 수가 없다. 이미 보유한 4~5칸은 잃지 않도록 복원한다.
            int slots = Math.Clamp(Math.Max(capacity, power), InitialCapacity, MaxPower);
            _power = new PowerStorage(slots, Math.Clamp(power, 0, slots));
            Mode = mode;
            ModeChanged?.Invoke(Mode);
            Changed?.Invoke();
        }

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

        // 제작한 셀만 저장 공간을 늘린다. 새 칸은 전력이 채워진 상태로 장착한다.
        internal void InstallPowerCell()
        {
            if (!CanExpandPower)
                return;

            _power = new PowerStorage(PowerCapacity + 1, Power + 1);
            Changed?.Invoke();
        }

        // 획득한 amount칸 중 실제로 받은 수량을 반환한다. 0이면 잔량 변경을 알리지 않는다
        public int AddPower(int amount)
        {
            int added = _power.Add(amount);
            if (added > 0)
                Changed?.Invoke();

            return added;
        }

        // 시설에 한 칸을 공급한다. 장비가 비었거나 시설이 가득 차면 false를 반환한다
        public bool TrySupplyPower(PowerStorage facility)
        {
            return TryTransferPower(_power, facility);
        }

        // 시설에서 한 칸을 회수한다. 시설이 비었거나 장비가 가득 차면 false를 반환한다
        public bool TryRecoverPower(PowerStorage facility)
        {
            return TryTransferPower(facility, _power);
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
                // 일반 모드는 누른 프레임에만 처리해 누르고 있는 동안 부족 안내가 반복되지 않게 한다
                if (!pressed)
                    return;

                if (Ammo <= 0)
                {
                    ResourceShortage?.Invoke(AttackKind.Normal);
                    return;
                }

                Ammo--;
                NotifyAttack(AttackKind.Normal);
                return;
            }

            if (pressed)
            {
                // 전력이 한 칸이면 짧게 눌러 사용할 수 있으므로 충전 비용은 놓는 시점에 확인한다
                if (Power < BasicPulseCost)
                {
                    CancelAttack();
                    ResourceShortage?.Invoke(AttackKind.Pulse);
                    return;
                }

                _pulseStartTime = now;
            }

            // 충전을 취소한 뒤 들어온 해제 입력과 이미 처리한 해제 입력을 무시한다
            if (!released || !_pulseStartTime.HasValue)
                return;

            // 누른 시간을 먼저 판별하고 시작 시각을 지운다. 전력이 부족해도 같은 해제 입력을 다시 처리하지 않는다
            // 정확히 완료 시각에 놓아도 경과 시간의 뺄셈 오차로 기본 펄스가 나가지 않게 한다
            bool charged = now >= _pulseStartTime.Value + ChargeSeconds;
            CancelAttack();
            int cost = charged ? ChargedPulseCost : BasicPulseCost;
            AttackKind kind = charged ? AttackKind.ChargedPulse : AttackKind.Pulse;
            if (!_power.TrySpend(cost))
            {
                ResourceShortage?.Invoke(kind);
                return;
            }

            NotifyAttack(kind);
        }

        // 입력이 끊긴 뒤 버튼을 놓아도 이전 펄스가 실행되지 않도록 한다
        public void CancelAttack()
        {
            _pulseStartTime = null;
        }

        // 양쪽 수량을 확정한 뒤 한 번만 알린다. 알림 도중 다시 들어오는 이동 요청은 거절한다
        private bool TryTransferPower(PowerStorage source, PowerStorage destination)
        {
            if (_isTransferring || !source.TryTransferTo(destination))
                return false;

            _isTransferring = true;
            try
            {
                Changed?.Invoke();
            }
            finally
            {
                _isTransferring = false;
            }

            return true;
        }

        // 비용을 지불한 뒤 잔량 변경과 실제 실행한 공격 종류를 알린다
        private void NotifyAttack(AttackKind kind)
        {
            Changed?.Invoke();
            // HUD가 잔량을 갱신하며 이전 표시를 지운 뒤에 새 판정을 요청한다
            AttackPerformed?.Invoke(kind);
        }
    }
}
