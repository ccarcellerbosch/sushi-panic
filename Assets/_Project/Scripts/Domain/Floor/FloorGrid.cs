using System;
using System.Globalization;

namespace SushiPanic.Domain.Floor
{
    /// <summary>
    /// Which floor cells can be walked on. The one source of truth for cat pathfinding and, later, for furniture
    /// placement (spec §9). Cells are numbered row by row: <c>index = y * Columns + x</c>.
    /// </summary>
    public sealed class FloorGrid
    {
        private readonly bool[] _blocked;

        public FloorGrid(int columns, int rows)
        {
            if (columns < 1 || rows < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(columns), "A floor needs at least one cell.");
            }

            Columns = columns;
            Rows = rows;
            _blocked = new bool[columns * rows];
        }

        public int Columns { get; }
        public int Rows { get; }
        public int CellCount => _blocked.Length;

        public bool Contains(FloorCell cell) => cell.X >= 0 && cell.X < Columns && cell.Y >= 0 && cell.Y < Rows;

        public bool IsWalkable(FloorCell cell) => Contains(cell) && !_blocked[IndexOf(cell)];

        public void Block(FloorRect area)
        {
            if (!area.IsInside(Columns, Rows))
            {
                throw new ArgumentOutOfRangeException(nameof(area), "The area " + Describe(area) + " is off the floor.");
            }

            for (int y = area.Y; y < area.Y + area.Height; y++)
            {
                for (int x = area.X; x < area.X + area.Width; x++)
                {
                    _blocked[y * Columns + x] = true;
                }
            }
        }

        public int IndexOf(FloorCell cell) => cell.Y * Columns + cell.X;

        public FloorCell CellAt(int index) => new FloorCell(index % Columns, index / Columns);

        private static string Describe(FloorRect area) => string.Format(CultureInfo.InvariantCulture,
            "({0}, {1}) {2}x{3}", area.X, area.Y, area.Width, area.Height);
    }
}
