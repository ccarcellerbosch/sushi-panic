using System.Collections.Generic;
using System.Linq;
using SushiPanic.Domain.Catalogue;

namespace SushiPanic.Domain.Board
{
    /// <summary>
    /// Which dishes have appeared on the board at least once: for the "New dish!" bonus (spec §4) and for the level
    /// customers ask for (spec §7).
    /// </summary>
    internal sealed class DiscoveryLog
    {
        private readonly bool[][] _seenByChain;

        public DiscoveryLog(IEnumerable<ChainDefinition> chains)
        {
            _seenByChain = chains.Select(chain => new bool[chain.LevelCount]).ToArray();
        }

        /// <summary>Marks the item as seen. Returns true only the first time.</summary>
        public bool Record(Item item)
        {
            bool[] seen = _seenByChain[item.Chain];
            if (seen[item.Level - 1])
            {
                return false;
            }

            seen[item.Level - 1] = true;
            return true;
        }

        /// <summary>The levels of a chain seen so far, as bits: bit n − 1 is level n.</summary>
        public int Mask(int chain)
        {
            bool[] seen = _seenByChain[chain];
            int mask = 0;
            for (int level = 1; level <= seen.Length; level++)
            {
                if (seen[level - 1])
                {
                    mask |= 1 << (level - 1);
                }
            }

            return mask;
        }

        /// <summary>Replaces the levels seen in a chain. False, changing nothing, when a bit names a level past the chain.</summary>
        public bool TrySetMask(int chain, int mask)
        {
            bool[] seen = _seenByChain[chain];
            if (seen.Length < 31 && mask >> seen.Length != 0)
            {
                return false;
            }

            for (int level = 1; level <= seen.Length; level++)
            {
                seen[level - 1] = (mask & (1 << (level - 1))) != 0;
            }

            return true;
        }

        public bool IsSeen(Item item) => _seenByChain[item.Chain][item.Level - 1];

        /// <summary>The highest level of the chain seen so far, or 0 before the first.</summary>
        public int BestLevel(int chain)
        {
            bool[] seen = _seenByChain[chain];
            for (int level = seen.Length; level > 0; level--)
            {
                if (seen[level - 1])
                {
                    return level;
                }
            }

            return 0;
        }
    }
}
