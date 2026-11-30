namespace SushiPanic.Domain.Board
{
    /// <summary>What views may know about the board. Cells are numbered row by row: <c>cell = y * Columns + x</c>.</summary>
    public interface IReadOnlyMergeBoard
    {
        int Columns { get; }
        int Rows { get; }
        int CellCount { get; }
        int EmptyCellCount { get; }

        bool TryGetItem(int cell, out Item item);
    }
}
