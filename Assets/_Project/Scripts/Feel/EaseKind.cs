namespace SushiPanic.Feel
{
    /// <summary>Easing curves that config assets can pick by name. Evaluated by <see cref="Ease.Evaluate"/>.</summary>
    public enum EaseKind
    {
        Linear = 0,
        OutQuad = 1,
        OutCubic = 2,
        InCubic = 3,
        InOutSine = 4,
        OutBack = 5,
        InBack = 6,
    }
}
