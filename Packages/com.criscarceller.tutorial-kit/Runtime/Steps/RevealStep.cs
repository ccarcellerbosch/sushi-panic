using System;

namespace TutorialKit
{
    /// <summary>
    /// Shows features that stayed hidden until the tutorial got to them, such as a shop button, and remembers it, so
    /// they show from the start of every later session. Ends at once.
    /// </summary>
    public sealed class RevealStep : TutorialStep
    {
        private readonly string[] _features;

        public RevealStep(params string[] features)
        {
            _features = features ?? throw new ArgumentNullException(nameof(features));
        }

        public override void Enter(TutorialContext context)
        {
            foreach (string feature in _features)
            {
                context.Progress.Reveal(feature);
                context.Stage.Reveal(feature);
            }
        }

        public override bool Tick(TutorialContext context, float deltaTime) => true;
    }
}
