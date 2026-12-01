using System;
using SushiPanic.Domain.Board;

namespace SushiPanic.Domain.Orders
{
    /// <summary>What a customer asks for: one item, or two once the player is used to orders (spec §7).</summary>
    public readonly struct Order
    {
        private readonly Item _first;
        private readonly Item _second;

        public Order(Item item, int reward)
            : this(item, default, 1, reward)
        {
        }

        public Order(Item first, Item second, int reward)
            : this(first, second, 2, reward)
        {
        }

        private Order(Item first, Item second, int count, int reward)
        {
            if (reward < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(reward), reward, "A reward can't be negative.");
            }

            _first = first;
            _second = second;
            Count = count;
            Reward = reward;
        }

        /// <summary>1 or 2 items.</summary>
        public int Count { get; }

        /// <summary>Coins paid when the order is served.</summary>
        public int Reward { get; }

        public Item this[int index]
        {
            get
            {
                if (index < 0 || index >= Count)
                {
                    throw new ArgumentOutOfRangeException(nameof(index), index, "The order has " + Count + " item(s).");
                }

                return index == 0 ? _first : _second;
            }
        }

        public bool Contains(Item item) => _first == item || (Count == 2 && _second == item);
    }
}
