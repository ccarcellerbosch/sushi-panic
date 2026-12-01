using System;
using SushiPanic.Domain.Catalogue;

namespace SushiPanic.Domain.Economy
{
    /// <summary>Coin values that follow a formula rather than a table (spec §4 and §7).</summary>
    public static class EconomyRules
    {
        /// <summary>A new dish pays this many times its sell value, once.</summary>
        public const int NewDishBonusMultiplier = 5;

        // 2^(level - 1) must fit in an int.
        private const int MaxLevelWithSellValue = 31;

        private const double OrderRewardBase = 8.0;
        private const double OrderRewardGrowth = 2.1;

        /// <summary>Sell value of an item: 2^(level − 1). Deliberately poor, because selling exists to free cells.</summary>
        public static int SellValue(int level)
        {
            if (level < 1 || level > MaxLevelWithSellValue)
            {
                throw new ArgumentOutOfRangeException(nameof(level), level, "Item levels start at 1.");
            }

            return 1 << (level - 1);
        }

        /// <summary>Bonus paid the first time a level of a chain appears on the board.</summary>
        public static int NewDishBonus(int level) => NewDishBonusMultiplier * SellValue(level);

        /// <summary>
        /// What a customer pays for one item: round(8 × 2.1^(level − 1)). It grows faster than the sell value, so serving
        /// always beats selling (spec §7).
        /// </summary>
        public static int OrderReward(int level)
        {
            if (level < 1 || level > GameCatalogue.MaxChainLength)
            {
                throw new ArgumentOutOfRangeException(nameof(level), level, "Item levels start at 1.");
            }

            return (int)Math.Round(OrderRewardBase * Math.Pow(OrderRewardGrowth, level - 1), MidpointRounding.AwayFromZero);
        }
    }
}
