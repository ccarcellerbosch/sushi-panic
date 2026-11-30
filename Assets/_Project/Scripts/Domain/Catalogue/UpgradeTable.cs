using System;
using System.Collections.Generic;
using System.Linq;

namespace SushiPanic.Domain.Catalogue
{
    /// <summary>
    /// What each station upgrade level does and what it costs (spec §5). Levels count from 1, the base level.
    /// The quality level picks the spawn table row directly, so it needs no table of its own.
    /// </summary>
    public sealed class UpgradeTable
    {
        private const int FirstPaidLevel = 2;

        private readonly TimeSpan[] _chargeTimes;
        private readonly int[] _capacities;
        private readonly int[] _bonusChancePercents;
        private readonly int[][] _costsByKind;

        public UpgradeTable(
            IEnumerable<TimeSpan> chargeTimes,
            IEnumerable<int> capacities,
            IEnumerable<int> bonusChancePercents,
            IEnumerable<int> speedCosts,
            IEnumerable<int> capacityCosts,
            IEnumerable<int> quantityCosts,
            IEnumerable<int> qualityCosts)
        {
            _chargeTimes = chargeTimes.ToArray();
            _capacities = capacities.ToArray();
            _bonusChancePercents = bonusChancePercents.ToArray();

            // Indexed by UpgradeKind.
            _costsByKind = new[] { speedCosts.ToArray(), capacityCosts.ToArray(), quantityCosts.ToArray(), qualityCosts.ToArray() };
        }

        public int MaxLevel => _chargeTimes.Length;

        /// <summary>Time to recharge one charge at this speed level.</summary>
        public TimeSpan ChargeTime(int speedLevel) => _chargeTimes[Index(speedLevel)];

        public int Capacity(int capacityLevel) => _capacities[Index(capacityLevel)];

        /// <summary>Chance, in percent, that a tap spawns a second item for free.</summary>
        public int BonusChancePercent(int quantityLevel) => _bonusChancePercents[Index(quantityLevel)];

        /// <summary>Cost to go from <paramref name="level"/> − 1 to <paramref name="level"/>.</summary>
        public int CostToReach(UpgradeKind kind, int level)
        {
            if (level < FirstPaidLevel || level > MaxLevel)
            {
                throw new ArgumentOutOfRangeException(nameof(level), level, "Only levels above the base level cost coins.");
            }

            return _costsByKind[(int)kind][level - FirstPaidLevel];
        }

        public void Validate(ICollection<string> problems)
        {
            if (MaxLevel == 0)
            {
                problems.Add("Upgrades need at least the base level.");
                return;
            }

            if (_capacities.Length != MaxLevel || _bonusChancePercents.Length != MaxLevel)
            {
                problems.Add("Speed, capacity and quantity upgrades must define the same number of levels.");
            }

            if (_chargeTimes.Any(time => time <= TimeSpan.Zero))
            {
                problems.Add("Every charge time must be longer than zero.");
            }

            if (_capacities.Any(capacity => capacity < 1))
            {
                problems.Add("Every capacity must hold at least one charge.");
            }

            if (_bonusChancePercents.Any(percent => percent < 0 || percent > 100))
            {
                problems.Add("Bonus chances must be between 0 and 100 %.");
            }

            foreach (UpgradeKind kind in Enum.GetValues(typeof(UpgradeKind)))
            {
                int[] costs = _costsByKind[(int)kind];
                if (costs.Length != MaxLevel - 1)
                {
                    problems.Add($"{kind} upgrades need one cost per level above the base level.");
                }

                if (costs.Any(cost => cost <= 0))
                {
                    problems.Add($"{kind} upgrade costs must be positive.");
                }
            }
        }

        private int Index(int level)
        {
            if (level < 1 || level > MaxLevel)
            {
                throw new ArgumentOutOfRangeException(nameof(level), level, "Upgrade levels start at 1.");
            }

            return level - 1;
        }
    }
}
