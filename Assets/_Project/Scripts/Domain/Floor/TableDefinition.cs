namespace SushiPanic.Domain.Floor
{
    /// <summary>A dining table: the cells it covers and the walkable cell where its one customer sits (spec §7).</summary>
    public sealed class TableDefinition
    {
        public TableDefinition(FloorRect footprint, FloorCell seat)
        {
            Footprint = footprint;
            Seat = seat;
        }

        public FloorRect Footprint { get; }
        public FloorCell Seat { get; }
    }
}
