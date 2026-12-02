using System;

namespace TutorialKit
{
    /// <summary>Runs game code at this point of the tutorial, such as closing a panel or moving the camera. Ends at once.</summary>
    public sealed class ActionStep : TutorialStep
    {
        private readonly Action _action;

        public ActionStep(Action action) => _action = action ?? throw new ArgumentNullException(nameof(action));

        public override void Enter(TutorialContext context) => _action();

        public override bool Tick(TutorialContext context, float deltaTime) => true;
    }
}
