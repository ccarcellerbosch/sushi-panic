using SushiPanic.Game.Feedback;

namespace SushiPanic.Game.Platform
{
    /// <summary>Plays the feedback vibrations. Implementations must not allocate: they run on merges and drags.</summary>
    public interface IHaptics
    {
        void Play(HapticCue cue);
    }
}
