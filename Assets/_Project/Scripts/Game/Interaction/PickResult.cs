namespace SushiPanic.Game.Interaction
{
    /// <summary>The interactive roles of whatever a touch started on. Either or both may be null.</summary>
    public readonly struct PickResult
    {
        public static readonly PickResult Nothing = default;

        public readonly ITappable Tappable;
        public readonly IDraggable Draggable;

        public PickResult(ITappable tappable, IDraggable draggable)
        {
            Tappable = tappable;
            Draggable = draggable;
        }

        /// <summary>Draggable wins when an object is both: holding an item must never pan the camera.</summary>
        public PointerTargetKind Kind =>
            Draggable != null ? PointerTargetKind.Draggable :
            Tappable != null ? PointerTargetKind.Tappable :
            PointerTargetKind.None;
    }
}
