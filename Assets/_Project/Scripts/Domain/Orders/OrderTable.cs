using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using SushiPanic.Domain.Board;

namespace SushiPanic.Domain.Orders
{
    /// <summary>The authored numbers behind customers and their orders (spec §7).</summary>
    public sealed class OrderTable
    {
        /// <summary>The percentages for asking one level below, at, and above the best level discovered.</summary>
        private readonly int[] _levelOffsetPercents;

        public OrderTable(
            TimeSpan arrivalDelay,
            IEnumerable<int> levelOffsetPercents,
            int minLevel,
            int ordersBeforePairs,
            int pairChancePercent,
            int pairRewardPercent,
            Item firstOrder,
            VipRules vip)
        {
            ArrivalDelay = arrivalDelay;
            _levelOffsetPercents = levelOffsetPercents?.ToArray() ?? throw new ArgumentNullException(nameof(levelOffsetPercents));
            MinLevel = minLevel;
            OrdersBeforePairs = ordersBeforePairs;
            PairChancePercent = pairChancePercent;
            PairRewardPercent = pairRewardPercent;
            FirstOrder = firstOrder;
            Vip = vip ?? throw new ArgumentNullException(nameof(vip));
        }

        /// <summary>How long an empty table waits for its next customers.</summary>
        public TimeSpan ArrivalDelay { get; }

        /// <summary>Lowest level a generated order asks for.</summary>
        public int MinLevel { get; }

        /// <summary>Completed orders before some orders ask for two dishes.</summary>
        public int OrdersBeforePairs { get; }

        public int PairChancePercent { get; }

        /// <summary>A two-dish order pays this percentage of its two rewards added up.</summary>
        public int PairRewardPercent { get; }

        /// <summary>The scripted first order of the tutorial.</summary>
        public Item FirstOrder { get; }

        public VipRules Vip { get; }

        /// <summary>How far from the best discovered level an order lands, for a roll in [0, 100).</summary>
        public int LevelOffset(int roll)
        {
            int cumulative = 0;
            for (int index = 0; index < _levelOffsetPercents.Length; index++)
            {
                cumulative += _levelOffsetPercents[index];
                if (roll < cumulative)
                {
                    return index - 1;
                }
            }

            return _levelOffsetPercents.Length - 2;
        }

        public void Validate(ICollection<string> problems)
        {
            if (ArrivalDelay <= TimeSpan.Zero)
            {
                problems.Add("Customers need a positive arrival delay.");
            }

            if (_levelOffsetPercents.Length != 3 || _levelOffsetPercents.Any(percent => percent < 0) || _levelOffsetPercents.Sum() != 100)
            {
                problems.Add("Order levels need three chances (best - 1, best, best + 1) that add up to 100.");
            }

            if (MinLevel < 1)
            {
                problems.Add("Orders can't ask for a level below 1.");
            }

            if (OrdersBeforePairs < 0 || PairChancePercent < 0 || PairChancePercent > 100 || PairRewardPercent < 100)
            {
                problems.Add("Two-dish orders need a count of 0 or more, a chance from 0 to 100 and a reward of at least 100 %.");
            }

            if (FirstOrder.Level < MinLevel)
            {
                problems.Add("The first order asks for level " + FirstOrder.Level.ToString(CultureInfo.InvariantCulture) +
                             ", below the minimum order level.");
            }

            Vip.Validate(problems);
        }
    }
}
