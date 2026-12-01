namespace SushiPanic.Domain.Floor
{
    /// <summary>A block of floor cells, such as the footprint of a table or the board counter.</summary>
    public readonly struct FloorRect
    {
        public FloorRect(int x, int y, int width, int height)
        {
            X = x;
            Y = y;
            Width = width;
            Height = height;
        }

        public int X { get; }
        public int Y { get; }
        public int Width { get; }
        public int Height { get; }

        public bool IsInside(int columns, int rows) =>
            Width > 0 && Height > 0 && X >= 0 && Y >= 0 && X + Width <= columns && Y + Height <= rows;
    }
}
