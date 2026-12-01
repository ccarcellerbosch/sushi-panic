using System;
using SushiPanic.Domain.Board;

namespace SushiPanic.Domain.Orders
{
    /// <summary>
    /// What a group of customers asks for (spec §7): one dish per customer, up to <see cref="MaxDishes"/>. A VIP orders
    /// alone, pays more, and only waits for its <see cref="Patience"/>.
    /// </summary>
    public readonly struct Order
    {
        /// <summary>The most dishes an order holds; a table needs a seat for each.</summary>
        public const int MaxDishes = 2;

        private readonly Item _first;
        private readonly Item _second;

        private Order(Item first, Item second, int count, int reward, TimeSpan patience)
        {
            if (reward < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(reward), reward, "A reward can't be negative.");
            }

            _first = first;
            _second = second;
            Count = count;
            Reward = reward;
            Patience = patience;
        }

        /// <summary>1 or 2 dishes, one per customer.</summary>
        public int Count { get; }

        /// <summary>Coins paid when the order is served.</summary>
        public int Reward { get; }

        /// <summary>How long a VIP waits before leaving. Zero for everyone else, who waits forever.</summary>
        public TimeSpan Patience { get; }

        public bool IsVip => Patience > TimeSpan.Zero;

        public Item this[int dish]
        {
            get
            {
                if (dish < 0 || dish >= Count)
                {
                    throw new ArgumentOutOfRangeException(nameof(dish), dish, "The order has " + Count + " dish(es).");
                }

                return dish == 0 ? _first : _second;
            }
        }

        public static Order Single(Item dish, int reward) => new Order(dish, default, 1, reward, TimeSpan.Zero);

        public static Order Pair(Item first, Item second, int reward) => new Order(first, second, 2, reward, TimeSpan.Zero);

        public static Order Vip(Item dish, int reward, TimeSpan patience)
        {
            if (patience <= TimeSpan.Zero)
            {
                throw new ArgumentOutOfRangeException(nameof(patience), patience, "A VIP needs some patience.");
            }

            return new Order(dish, default, 1, reward, patience);
        }

        public bool Contains(Item item) => _first == item || (Count == 2 && _second == item);
    }
}
