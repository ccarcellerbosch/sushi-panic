using System;

namespace SushiPanic.Domain.Floor
{
    /// <summary>
    /// Which floor cells can be walked on, for cat pathfinding (spec §9). The floor service writes it from the same
    /// layout that checks furniture placement. Cells are numbered row by row: <c>index = y * Columns + x</c>.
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

        /// <summary>Replaces every cell at once, one entry per cell index: true is blocked.</summary>
        public void Load(bool[] blocked)
        {
            if (blocked == null || blocked.Length != _blocked.Length)
            {
                throw new ArgumentException("One entry per cell is needed.", nameof(blocked));
            }

            Array.Copy(blocked, _blocked, _blocked.Length);
        }

        public int IndexOf(FloorCell cell) => cell.Y * Columns + cell.X;

        public FloorCell CellAt(int index) => new FloorCell(index % Columns, index / Columns);
    }
}
