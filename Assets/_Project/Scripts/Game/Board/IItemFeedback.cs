namespace SushiPanic.Game.Board
{
    /// <summary>The moments of a drag that only the board view sees, for sound and vibration (spec §12).</summary>
    public interface IItemFeedback
    {
        void OnItemPicked();
        /// <param name="cell">Centre of the cell the dragged dish would merge with, on the board's surface.</param>
        void OnMergeHovered(UnityEngine.Vector3 cell);
        void OnItemReturned();
        void OnGateLocked();
    }
}
