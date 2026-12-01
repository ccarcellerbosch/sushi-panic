namespace SushiPanic.Game.Board
{
    /// <summary>What an item does when its arc ends.</summary>
    public enum ArcEnding
    {
        /// <summary>Lands with a squash and stays: spawned items, undone sales.</summary>
        Land = 0,

        /// <summary>Shrinks to nothing along the way: merged into another item, or sold.</summary>
        Shrink = 1,
    }
}
