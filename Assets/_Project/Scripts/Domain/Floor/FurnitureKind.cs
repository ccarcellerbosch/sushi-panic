namespace SushiPanic.Domain.Floor
{
    public enum FurnitureKind
    {
        /// <summary>Seats customers: each one placed opens a table for orders (spec §7).</summary>
        Table = 0,

        /// <summary>Only for looks (spec §9).</summary>
        Decoration = 1,
    }
}
