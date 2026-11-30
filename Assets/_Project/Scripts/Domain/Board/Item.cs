using System;
using System.Globalization;

namespace SushiPanic.Domain.Board
{
    /// <summary>A dish on the board: a level of one chain. Two items merge when they are equal.</summary>
    public readonly struct Item : IEquatable<Item>
    {
        public Item(int chain, int level)
        {
            if (chain < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(chain), chain, "Chain indices start at 0.");
            }

            if (level < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(level), level, "Item levels start at 1.");
            }

            Chain = chain;
            Level = level;
        }

        /// <summary>Index of the chain in the catalogue.</summary>
        public int Chain { get; }

        public int Level { get; }

        public Item NextLevel() => new Item(Chain, Level + 1);

        public bool Equals(Item other) => Chain == other.Chain && Level == other.Level;

        public override bool Equals(object obj) => obj is Item other && Equals(other);

        public override int GetHashCode() => (Chain * 397) ^ Level;

        public static bool operator ==(Item left, Item right) => left.Equals(right);

        public static bool operator !=(Item left, Item right) => !left.Equals(right);

        public override string ToString() =>
            "chain " + Chain.ToString(CultureInfo.InvariantCulture) + " L" + Level.ToString(CultureInfo.InvariantCulture);
    }
}
