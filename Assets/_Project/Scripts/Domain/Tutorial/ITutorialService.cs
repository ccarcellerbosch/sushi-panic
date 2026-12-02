using System;
using SushiPanic.Domain.Save;
using SushiPanic.Domain.Services;

namespace SushiPanic.Domain.Tutorial
{
    /// <summary>
    /// The short tutorial (spec §2, §8): which beat comes next, and whether pointing it out makes sense right now. A
    /// beat counts as done as soon as the player does it, in any order, so nobody is told to do what they did already.
    /// </summary>
    public interface ITutorialService : IService, ISaveParticipant
    {
        event Action<TutorialStep> OnStepChanged;

        /// <summary>The first beat not done yet; <see cref="TutorialStep.Done"/> once all are.</summary>
        TutorialStep Current { get; }

        /// <summary>
        /// Whether the current beat can be done now: a pair to merge, an order ready, coins for an upgrade or a
        /// decoration. Cheap enough to ask every frame.
        /// </summary>
        bool IsReady { get; }

        /// <summary>Two board cells whose dishes merge, the first dropped on the second.</summary>
        bool TryGetMergePair(out int from, out int into);

        /// <summary>A table whose order the board can serve now.</summary>
        bool TryGetServableTable(out int table);
    }
}
