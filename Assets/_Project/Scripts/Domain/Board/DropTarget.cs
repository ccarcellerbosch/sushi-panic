namespace SushiPanic.Domain.Board
{
    /// <summary>Where the player released a dragged item.</summary>
    public readonly struct DropTarget
    {
        public static readonly DropTarget SellBin = new DropTarget(DropTargetKind.SellBin, 0);
        public static readonly DropTarget Nowhere = new DropTarget(DropTargetKind.Nowhere, 0);

        private DropTarget(DropTargetKind kind, int cell)
        {
            Kind = kind;
            Cell = cell;
        }

        public DropTargetKind Kind { get; }

        /// <summary>The target cell. Only meaningful when <see cref="Kind"/> is <see cref="DropTargetKind.Cell"/>.</summary>
        public int Cell { get; }

        public static DropTarget OnCell(int cell) => new DropTarget(DropTargetKind.Cell, cell);
    }
}
