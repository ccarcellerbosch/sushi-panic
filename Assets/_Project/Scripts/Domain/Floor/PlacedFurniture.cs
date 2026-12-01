namespace SushiPanic.Domain.Floor
{
    /// <summary>A piece of furniture on the floor. Its id stays the same while it is moved and turned.</summary>
    public sealed class PlacedFurniture
    {
        public const int NoTable = -1;

        internal PlacedFurniture(int id, FurniturePlacement placement, int tableSlot)
        {
            Id = id;
            Placement = placement;
            TableSlot = tableSlot;
        }

        public int Id { get; }

        public FurniturePlacement Placement { get; internal set; }

        /// <summary>For a table, which order table it is (see <see cref="IFloorService.TryGetTable"/>); otherwise <see cref="NoTable"/>.</summary>
        public int TableSlot { get; }

        public bool IsTable => TableSlot != NoTable;
    }
}
