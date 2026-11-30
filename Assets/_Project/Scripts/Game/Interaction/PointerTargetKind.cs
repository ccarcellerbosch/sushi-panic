namespace SushiPanic.Game.Interaction
{
    /// <summary>What was under the finger when a touch started. Decides which gestures the touch can become.</summary>
    public enum PointerTargetKind
    {
        None,
        Tappable,
        Draggable,
    }
}
