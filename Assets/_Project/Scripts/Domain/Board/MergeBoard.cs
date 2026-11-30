using System;
using System.Globalization;

namespace SushiPanic.Domain.Board
{
    /// <summary>
    /// The board's cells and what sits in them. The source of truth for the board: views only mirror it (spec §4).
    /// It enforces occupancy; <see cref="BoardService"/> decides what a move means.
    /// </summary>
    public sealed class MergeBoard : IReadOnlyMergeBoard
    {
        private readonly Item?[] _cells;

        public MergeBoard(int columns, int rows)
        {
            if (columns < 1 || rows < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(columns), "A board needs at least one cell.");
            }

            Columns = columns;
            Rows = rows;
            _cells = new Item?[columns * rows];
            EmptyCellCount = _cells.Length;
        }

        public int Columns { get; }
        public int Rows { get; }
        public int CellCount => _cells.Length;
        public int EmptyCellCount { get; private set; }

        public bool TryGetItem(int cell, out Item item)
        {
            CheckCell(cell);
            Item? stored = _cells[cell];
            item = stored.GetValueOrDefault();
            return stored.HasValue;
        }

        public void Place(int cell, Item item)
        {
            CheckCell(cell);
            if (_cells[cell].HasValue)
            {
                throw new InvalidOperationException("Cell " + Name(cell) + " is already occupied.");
            }

            _cells[cell] = item;
            EmptyCellCount--;
        }

        public Item Remove(int cell)
        {
            CheckCell(cell);
            Item? stored = _cells[cell];
            if (!stored.HasValue)
            {
                throw new InvalidOperationException("Cell " + Name(cell) + " is empty.");
            }

            _cells[cell] = null;
            EmptyCellCount++;
            return stored.Value;
        }

        public void Move(int from, int to)
        {
            CheckCell(to);
            if (_cells[to].HasValue)
            {
                throw new InvalidOperationException("Cell " + Name(to) + " is already occupied.");
            }

            Place(to, Remove(from));
        }

        public void Swap(int first, int second)
        {
            CheckCell(first);
            CheckCell(second);
            if (!_cells[first].HasValue || !_cells[second].HasValue)
            {
                throw new InvalidOperationException("Only two occupied cells can swap.");
            }

            (_cells[first], _cells[second]) = (_cells[second], _cells[first]);
        }

        /// <summary>
        /// Finds the empty cell whose centre is closest to <paramref name="point"/>. Ties go to the lowest cell index (spec §5).
        /// </summary>
        public bool TryFindClosestEmptyCell(BoardPoint point, out int cell)
        {
            cell = 0;
            bool found = false;
            float bestDistance = float.MaxValue;

            for (int index = 0; index < _cells.Length; index++)
            {
                if (_cells[index].HasValue)
                {
                    continue;
                }

                float dx = index % Columns - point.X;
                float dy = index / Columns - point.Y;
                float distance = dx * dx + dy * dy;

                // Strictly closer only: scanning in index order keeps the lowest index on a tie.
                if (distance < bestDistance)
                {
                    bestDistance = distance;
                    cell = index;
                    found = true;
                }
            }

            return found;
        }

        private void CheckCell(int cell)
        {
            if (cell < 0 || cell >= _cells.Length)
            {
                throw new ArgumentOutOfRangeException(nameof(cell), cell, "The board has cells 0 to " + Name(_cells.Length - 1) + ".");
            }
        }

        private static string Name(int cell) => cell.ToString(CultureInfo.InvariantCulture);
    }
}
