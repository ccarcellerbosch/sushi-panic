namespace SushiPanic.Domain.Floor
{
    /// <summary>Whether furniture may go somewhere, and if not, why (spec §9: the rejection message says why).</summary>
    public enum PlacementCheck
    {
        Allowed = 0,

        /// <summary>Part of it would stand off the floor.</summary>
        OffFloor = 1,

        /// <summary>It would overlap fixed furniture or another piece.</summary>
        Overlaps = 2,

        /// <summary>It would cover a reserved cell: the entrance, a station front, or a table's seat.</summary>
        CoversReserved = 3,

        /// <summary>A customer could no longer walk from the entrance to some seat.</summary>
        BlocksPath = 4,

        /// <summary>Customers are at this table, so it can't move or be stored.</summary>
        TableInUse = 5,

        /// <summary>It is the last table on the floor, so it can't be stored.</summary>
        LastTable = 6,
    }
}
