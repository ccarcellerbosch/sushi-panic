using System.Collections.Generic;

namespace SushiPanic.Domain.Floor
{
    /// <summary>A table as it stands on the floor: the cells it covers and its seats, turned with it.</summary>
    public sealed class TableLayout
    {
        private readonly FloorCell[] _seats;

        internal TableLayout(FloorRect footprint, FloorCell[] seats)
        {
            Footprint = footprint;
            _seats = seats;
        }

        public FloorRect Footprint { get; }

        /// <summary>One per dish an order can hold: seat n is for dish n.</summary>
        public IReadOnlyList<FloorCell> Seats => _seats;
    }
}
