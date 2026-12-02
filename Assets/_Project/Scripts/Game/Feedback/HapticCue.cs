namespace SushiPanic.Game.Feedback
{
    /// <summary>The vibrations of the feedback matrix (spec §12), lightest first.</summary>
    public enum HapticCue
    {
        Selection = 0,
        Light = 1,
        Medium = 2,
        Warning = 3,
        Success = 4,
    }
}
