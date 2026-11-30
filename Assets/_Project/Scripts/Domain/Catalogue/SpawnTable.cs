using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using SushiPanic.Domain.Core;

namespace SushiPanic.Domain.Catalogue
{
    /// <summary>
    /// Authored chances, in whole percent, of each item level a station spawns. One row per quality level (spec §5).
    /// </summary>
    /// <remarks>
    /// Levels the player cannot reach yet spawn at 0 %: their chance folds into the highest reachable level,
    /// so the effective row still sums to 100. Example: Q3 without Nori gives L1 55 %, L2 45 %.
    /// </remarks>
    public sealed class SpawnTable
    {
        public const int PercentTotal = 100;

        private readonly int[][] _rows;

        public SpawnTable(IEnumerable<IEnumerable<int>> rows)
        {
            if (rows == null)
            {
                throw new ArgumentNullException(nameof(rows));
            }

            _rows = rows.Select(row => row.ToArray()).ToArray();
        }

        /// <summary>Number of rows. Quality level <c>q</c> uses row <c>q</c>, counting from 1.</summary>
        public int QualityCount => _rows.Length;

        /// <summary>Highest level any row can spawn.</summary>
        public int LevelCount
        {
            get
            {
                int longest = 0;
                foreach (int[] row in _rows)
                {
                    longest = Math.Max(longest, row.Length);
                }

                return longest;
            }
        }

        /// <summary>Chance of <paramref name="level"/> after folding every level above <paramref name="highestReachableLevel"/>.</summary>
        public int EffectivePercent(int quality, int level, int highestReachableLevel)
        {
            int[] row = Row(quality);
            int top = TopLevel(row, highestReachableLevel);
            if (level < 1 || level > top)
            {
                return 0;
            }

            if (level < top)
            {
                return row[level - 1];
            }

            int folded = 0;
            for (int index = top - 1; index < row.Length; index++)
            {
                folded += row[index];
            }

            return folded;
        }

        /// <summary>Rolls a level from the folded row. Allocation-free.</summary>
        public int Roll(int quality, int highestReachableLevel, IRandom random)
        {
            int[] row = Row(quality);
            int top = TopLevel(row, highestReachableLevel);
            int roll = random.NextInt(0, PercentTotal);
            int cumulative = 0;

            // Every level below the top keeps its own chance; the top level takes the rest, folded levels included.
            for (int level = 1; level < top; level++)
            {
                cumulative += row[level - 1];
                if (roll < cumulative)
                {
                    return level;
                }
            }

            return top;
        }

        public void Validate(ICollection<string> problems)
        {
            if (_rows.Length == 0)
            {
                problems.Add("The spawn table has no rows.");
            }

            for (int index = 0; index < _rows.Length; index++)
            {
                int[] row = _rows[index];
                string name = "Spawn table Q" + (index + 1).ToString(CultureInfo.InvariantCulture);
                if (row.Length == 0)
                {
                    problems.Add(name + " is empty.");
                    continue;
                }

                if (row.Any(percent => percent < 0))
                {
                    problems.Add(name + " has a negative chance.");
                }

                int sum = row.Sum();
                if (sum != PercentTotal)
                {
                    problems.Add(name + " sums to " + sum.ToString(CultureInfo.InvariantCulture) + " instead of 100.");
                }
            }
        }

        private int[] Row(int quality)
        {
            if (quality < 1 || quality > _rows.Length)
            {
                throw new ArgumentOutOfRangeException(nameof(quality), quality, "Quality levels start at 1.");
            }

            return _rows[quality - 1];
        }

        private static int TopLevel(int[] row, int highestReachableLevel)
        {
            if (highestReachableLevel < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(highestReachableLevel), highestReachableLevel, "Level 1 is always reachable.");
            }

            return Math.Min(row.Length, highestReachableLevel);
        }
    }
}
