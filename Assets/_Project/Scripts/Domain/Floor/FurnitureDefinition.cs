using System;
using System.Collections.Generic;
using System.Linq;

namespace SushiPanic.Domain.Floor
{
    /// <summary>A piece of furniture the shop sells (spec §9), as authored: size, price, and for tables, the seats.</summary>
    public sealed class FurnitureDefinition
    {
        private readonly FloorCell[] _seats;

        /// <param name="seats">Seat cells relative to the unrotated footprint's corner; they lie just outside it.</param>
        /// <param name="maxBought">How many the shop sells; 0 for no limit.</param>
        public FurnitureDefinition(string id, FurnitureKind kind, int width, int height, int price, int maxBought, IEnumerable<FloorCell> seats)
        {
            Id = id;
            Kind = kind;
            Width = width;
            Height = height;
            Price = price;
            MaxBought = maxBought;
            _seats = seats?.ToArray() ?? throw new ArgumentNullException(nameof(seats));
        }

        public string Id { get; }
        public FurnitureKind Kind { get; }
        public int Width { get; }
        public int Height { get; }
        public int Price { get; }

        /// <summary>How many the shop sells; 0 for no limit.</summary>
        public int MaxBought { get; }

        public IReadOnlyList<FloorCell> Seats => _seats;

        public bool IsTable => Kind == FurnitureKind.Table;
    }
}
