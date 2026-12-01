using System;
using System.Globalization;

namespace SushiPanic.Domain.Floor
{
    /// <summary>A cell of the restaurant floor grid (spec §9): x across from the left, y from the front.</summary>
    public readonly struct FloorCell : IEquatable<FloorCell>
    {
        public FloorCell(int x, int y)
        {
            X = x;
            Y = y;
        }

        public int X { get; }
        public int Y { get; }

        public bool Equals(FloorCell other) => X == other.X && Y == other.Y;

        public override bool Equals(object obj) => obj is FloorCell other && Equals(other);

        public override int GetHashCode() => (X * 397) ^ Y;

        public static bool operator ==(FloorCell left, FloorCell right) => left.Equals(right);

        public static bool operator !=(FloorCell left, FloorCell right) => !left.Equals(right);

        public override string ToString() =>
            "(" + X.ToString(CultureInfo.InvariantCulture) + ", " + Y.ToString(CultureInfo.InvariantCulture) + ")";
    }
}
