using System;
using System.Collections.Generic;
using System.Linq;

namespace SushiPanic.Domain.Floor
{
    /// <summary>
    /// A dining table: the cells it covers and the walkable cells where its customers sit, one per dish of an order
    /// (spec §7). Seat 0 takes the first dish.
    /// </summary>
    public sealed class TableDefinition
    {
        private readonly FloorCell[] _seats;

        public TableDefinition(FloorRect footprint, IEnumerable<FloorCell> seats)
        {
            Footprint = footprint;
            _seats = seats?.ToArray() ?? throw new ArgumentNullException(nameof(seats));
        }

        public FloorRect Footprint { get; }
        public IReadOnlyList<FloorCell> Seats => _seats;
    }
}
