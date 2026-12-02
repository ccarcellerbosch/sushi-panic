using System;

namespace TutorialKit
{
    /// <summary>What a step works with: the stage it shows itself on and the progress it may record.</summary>
    public sealed class TutorialContext
    {
        public TutorialContext(ITutorialStage stage, ITutorialProgress progress)
        {
            Stage = stage ?? throw new ArgumentNullException(nameof(stage));
            Progress = progress ?? throw new ArgumentNullException(nameof(progress));
        }

        public ITutorialStage Stage { get; }
        public ITutorialProgress Progress { get; }
    }
}
