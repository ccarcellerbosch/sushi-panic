using System;
using System.Collections.Generic;

namespace SushiPanic.Domain.Floor
{
    /// <summary>
    /// The furniture on the floor and the placement rules (spec §9): inside the floor, no overlap, no reserved cell,
    /// and every seat still reachable from the entrance. A check runs on fixed buffers, so it can run on every finger
    /// move while a piece is dragged.
    /// </summary>
    internal sealed class FloorLayout
    {
        public const int NoId = 0;

        private readonly FloorPlan _plan;
        private readonly IReadOnlyList<FurnitureDefinition> _catalogue;
        private readonly bool[] _fixed;
        private readonly bool[] _reserved;
        private readonly bool[] _blocked;
        private readonly bool[] _seats;
        private readonly bool[] _reached;
        private readonly int[] _queue;
        private readonly List<PlacedFurniture> _placed = new List<PlacedFurniture>();

        public FloorLayout(FloorPlan plan, IReadOnlyList<FurnitureDefinition> catalogue)
        {
            _plan = plan ?? throw new ArgumentNullException(nameof(plan));
            _catalogue = catalogue ?? throw new ArgumentNullException(nameof(catalogue));
            int cells = plan.Columns * plan.Rows;
            _fixed = new bool[cells];
            _reserved = new bool[cells];
            _blocked = new bool[cells];
            _seats = new bool[cells];
            _reached = new bool[cells];
            _queue = new int[cells];

            foreach (FloorRect obstacle in plan.Obstacles)
            {
                Mark(_fixed, obstacle);
            }

            foreach (FloorRect area in plan.Reserved)
            {
                Mark(_reserved, area);
            }

            _reserved[IndexOf(plan.Entrance)] = true;
        }

        public IReadOnlyList<PlacedFurniture> Placed => _placed;

        /// <summary>Order slots the floor needs: one per starting table and one per table the shop can sell.</summary>
        public static int CountTableSlots(FloorPlan plan, IReadOnlyList<FurnitureDefinition> catalogue)
        {
            int slots = 0;
            foreach (FurniturePlacement placement in plan.StartingLayout)
            {
                slots += catalogue[placement.Furniture].IsTable ? 1 : 0;
            }

            foreach (FurnitureDefinition definition in catalogue)
            {
                slots += definition.IsTable ? definition.MaxBought : 0;
            }

            return slots;
        }

        public FurnitureDefinition Definition(int furniture)
        {
            if (furniture < 0 || furniture >= _catalogue.Count)
            {
                throw new ArgumentOutOfRangeException(nameof(furniture), furniture, "No furniture has this index.");
            }

            return _catalogue[furniture];
        }

        public void Add(PlacedFurniture furniture) => _placed.Add(furniture);

        /// <summary>Walks the list itself, so it allocates nothing.</summary>
        public bool TryFind(int id, out PlacedFurniture found)
        {
            foreach (PlacedFurniture placed in _placed)
            {
                if (placed.Id == id)
                {
                    found = placed;
                    return true;
                }
            }

            found = null;
            return false;
        }

        public void Remove(PlacedFurniture furniture) => _placed.Remove(furniture);

        public void Clear() => _placed.Clear();

        /// <summary>Whether <paramref name="candidate"/> may stand where it says, with <paramref name="ignoredId"/> lifted off the floor.</summary>
        public PlacementCheck Check(FurniturePlacement candidate, int ignoredId)
        {
            FurnitureDefinition definition = Definition(candidate.Furniture);
            FloorRect footprint = candidate.Footprint(definition);
            if (!footprint.IsInside(_plan.Columns, _plan.Rows))
            {
                return PlacementCheck.OffFloor;
            }

            LoadOthers(ignoredId);
            for (int y = footprint.Y; y < footprint.Y + footprint.Height; y++)
            {
                for (int x = footprint.X; x < footprint.X + footprint.Width; x++)
                {
                    int index = y * _plan.Columns + x;
                    if (_blocked[index])
                    {
                        return PlacementCheck.Overlaps;
                    }

                    if (_reserved[index] || _seats[index])
                    {
                        return PlacementCheck.CoversReserved;
                    }
                }
            }

            Mark(_blocked, footprint);
            if (definition.IsTable && !HasFreeSeats(candidate, definition))
            {
                return PlacementCheck.BlocksPath;
            }

            Flood();
            foreach (PlacedFurniture placed in _placed)
            {
                if (placed.Id != ignoredId && placed.IsTable && !AreSeatsReached(placed.Placement))
                {
                    return PlacementCheck.BlocksPath;
                }
            }

            return definition.IsTable && !AreSeatsReached(candidate) ? PlacementCheck.BlocksPath : PlacementCheck.Allowed;
        }

        /// <summary>Writes the walkable cells of the current layout into <paramref name="grid"/>.</summary>
        public void WriteTo(FloorGrid grid)
        {
            LoadOthers(NoId);
            grid.Load(_blocked);
        }

        // Fixed furniture and every placed piece but one, and the seats of every table but that one.
        private void LoadOthers(int ignoredId)
        {
            Array.Copy(_fixed, _blocked, _fixed.Length);
            Array.Clear(_seats, 0, _seats.Length);
            foreach (PlacedFurniture placed in _placed)
            {
                if (placed.Id == ignoredId)
                {
                    continue;
                }

                FurnitureDefinition definition = _catalogue[placed.Placement.Furniture];
                Mark(_blocked, placed.Placement.Footprint(definition));
                for (int seat = 0; seat < definition.Seats.Count; seat++)
                {
                    FloorCell cell = placed.Placement.Seat(definition, seat);
                    if (Contains(cell))
                    {
                        _seats[IndexOf(cell)] = true;
                    }
                }
            }
        }

        private bool HasFreeSeats(FurniturePlacement placement, FurnitureDefinition definition)
        {
            for (int seat = 0; seat < definition.Seats.Count; seat++)
            {
                FloorCell cell = placement.Seat(definition, seat);
                // Two tables never share a seat: their customers would sit on each other.
                if (!Contains(cell) || _blocked[IndexOf(cell)] || _seats[IndexOf(cell)])
                {
                    return false;
                }
            }

            return true;
        }

        private bool AreSeatsReached(FurniturePlacement placement)
        {
            FurnitureDefinition definition = _catalogue[placement.Furniture];
            for (int seat = 0; seat < definition.Seats.Count; seat++)
            {
                FloorCell cell = placement.Seat(definition, seat);
                if (!Contains(cell) || !_reached[IndexOf(cell)])
                {
                    return false;
                }
            }

            return true;
        }

        // Breadth-first from the entrance over the walkable cells.
        private void Flood()
        {
            Array.Clear(_reached, 0, _reached.Length);
            int start = IndexOf(_plan.Entrance);
            if (_blocked[start])
            {
                return;
            }

            int head = 0;
            int tail = 0;
            _queue[tail++] = start;
            _reached[start] = true;
            int columns = _plan.Columns;
            while (head < tail)
            {
                int index = _queue[head++];
                int x = index % columns;
                Visit(index - columns, x, ref tail);
                Visit(index + columns, x, ref tail);
                Visit(index - 1, x - 1, ref tail);
                Visit(index + 1, x + 1, ref tail);
            }
        }

        /// <param name="column">The neighbour's column: a step left or right must not wrap into the next row.</param>
        private void Visit(int index, int column, ref int tail)
        {
            if (index < 0 || index >= _blocked.Length || column < 0 || column >= _plan.Columns)
            {
                return;
            }

            if (!_blocked[index] && !_reached[index])
            {
                _reached[index] = true;
                _queue[tail++] = index;
            }
        }

        private void Mark(bool[] cells, FloorRect area)
        {
            for (int y = area.Y; y < area.Y + area.Height; y++)
            {
                for (int x = area.X; x < area.X + area.Width; x++)
                {
                    cells[y * _plan.Columns + x] = true;
                }
            }
        }

        private bool Contains(FloorCell cell) => cell.X >= 0 && cell.X < _plan.Columns && cell.Y >= 0 && cell.Y < _plan.Rows;

        private int IndexOf(FloorCell cell) => cell.Y * _plan.Columns + cell.X;
    }
}
