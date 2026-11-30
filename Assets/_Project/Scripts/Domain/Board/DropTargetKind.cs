namespace SushiPanic.Domain.Board
{
    public enum DropTargetKind
    {
        /// <summary>A board cell.</summary>
        Cell,

        /// <summary>The sell bin next to the board.</summary>
        SellBin,

        /// <summary>Anywhere that accepts nothing; the item goes back to where it came from.</summary>
        Nowhere,
    }
}
