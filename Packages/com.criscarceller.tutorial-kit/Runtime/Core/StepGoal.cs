using System;

namespace TutorialKit
{
    /// <summary>What ends a step: a condition that becomes true, or a trigger that fires after the step started.</summary>
    public readonly struct StepGoal
    {
        private readonly Func<bool> _condition;
        private readonly TutorialTrigger _trigger;

        public StepGoal(Func<bool> condition)
        {
            _condition = condition ?? throw new ArgumentNullException(nameof(condition));
            _trigger = null;
        }

        public StepGoal(TutorialTrigger trigger)
        {
            _trigger = trigger ?? throw new ArgumentNullException(nameof(trigger));
            _condition = null;
        }

        public bool IsMet => _trigger != null ? _trigger.HasFired : _condition();

        /// <summary>Forgets what happened before the step started.</summary>
        public void Arm() => _trigger?.Reset();
    }
}
