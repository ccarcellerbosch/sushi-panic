namespace SushiPanic.Domain.Board
{
    /// <summary>
    /// A position in board cell coordinates: the centre of cell (x, y) is (x, y), with y = 0 the row nearest the player.
    /// Points may lie outside the board, such as a station's output.
    /// </summary>
    public readonly struct BoardPoint
    {
        public BoardPoint(float x, float y)
        {
            X = x;
            Y = y;
        }

        public float X { get; }
        public float Y { get; }
    }
}
