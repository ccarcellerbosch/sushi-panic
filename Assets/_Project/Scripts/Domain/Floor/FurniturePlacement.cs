using System;

namespace SushiPanic.Domain.Floor
{
    /// <summary>
    /// Where a piece of furniture stands: which piece, the corner of its footprint, and how many quarter turns it was
    /// rotated. Rotation is about the footprint, so seats turn with the table.
    /// </summary>
    public readonly struct FurniturePlacement
    {
        public const int QuarterTurnsPerTurn = 4;

        public FurniturePlacement(int furniture, FloorCell origin, int quarterTurns)
        {
            if (quarterTurns < 0 || quarterTurns >= QuarterTurnsPerTurn)
            {
                throw new ArgumentOutOfRangeException(nameof(quarterTurns), quarterTurns, "Quarter turns go from 0 to 3.");
            }

            Furniture = furniture;
            Origin = origin;
            QuarterTurns = quarterTurns;
        }

        /// <summary>Index of the piece in the furniture catalogue.</summary>
        public int Furniture { get; }

        /// <summary>The footprint's lowest cell, after rotation.</summary>
        public FloorCell Origin { get; }

        public int QuarterTurns { get; }

        public FurniturePlacement MovedTo(FloorCell origin) => new FurniturePlacement(Furniture, origin, QuarterTurns);

        public FurniturePlacement Rotated() => new FurniturePlacement(Furniture, Origin, (QuarterTurns + 1) % QuarterTurnsPerTurn);

        public FloorRect Footprint(FurnitureDefinition definition)
        {
            bool isSideways = QuarterTurns % 2 == 1;
            return new FloorRect(Origin.X, Origin.Y, isSideways ? definition.Height : definition.Width, isSideways ? definition.Width : definition.Height);
        }

        /// <summary>The floor cell of a table's seat, turned with the table.</summary>
        public FloorCell Seat(FurnitureDefinition definition, int seat)
        {
            FloorCell local = definition.Seats[seat];
            int width = definition.Width;
            int height = definition.Height;
            int x;
            int y;
            switch (QuarterTurns)
            {
                case 1:
                    x = local.Y;
                    y = width - 1 - local.X;
                    break;
                case 2:
                    x = width - 1 - local.X;
                    y = height - 1 - local.Y;
                    break;
                case 3:
                    x = height - 1 - local.Y;
                    y = local.X;
                    break;
                default:
                    x = local.X;
                    y = local.Y;
                    break;
            }

            return new FloorCell(Origin.X + x, Origin.Y + y);
        }
    }
}
