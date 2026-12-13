using System;

namespace Blackout.Core
{
    // 플레이어와 시설의 전력을 칸 단위로 저장하고 두 저장소 사이의 이동을 처리한다
    public sealed class PowerStorage
    {
        public int Capacity { get; }
        public int Amount { get; private set; }
        public bool IsFull => Amount == Capacity;

        // capacity는 최대 칸 수이며 initialAmount는 처음부터 채울 칸 수다
        public PowerStorage(int capacity, int initialAmount = 0)
        {
            // 한 칸도 담을 수 없는 저장소 설정을 막는다
            if (capacity < 1)
                throw new ArgumentOutOfRangeException(nameof(capacity));

            // 시작부터 전력이 음수이거나 용량을 넘는 설정을 막는다
            if (initialAmount < 0 || initialAmount > capacity)
                throw new ArgumentOutOfRangeException(nameof(initialAmount));

            Capacity = capacity;
            Amount = initialAmount;
        }

        // 획득한 amount칸 중 빈 공간만큼 채운다. 양수가 아니거나 가득 찼으면 0을 반환한다
        public int Add(int amount)
        {
            if (amount <= 0)
                return 0;

            int added = Math.Min(amount, Capacity - Amount);
            Amount += added;
            return added;
        }

        // cost칸을 모두 지불할 수 있을 때만 차감한다. 잘못된 비용이나 잔량 부족이면 false를 반환한다
        public bool TrySpend(int cost)
        {
            if (cost <= 0 || cost > Amount)
                return false;

            Amount -= cost;
            return true;
        }

        // destination에 한 칸을 옮긴다. 같은 저장소이거나 출발지가 비었거나 목적지가 가득 차면 양쪽을 유지한다
        public bool TryTransferTo(PowerStorage destination)
        {
            if (destination == this || destination.IsFull)
                return false;

            if (Amount == 0)
                return false;

            Amount--;
            destination.Amount++;
            return true;
        }
    }
}
