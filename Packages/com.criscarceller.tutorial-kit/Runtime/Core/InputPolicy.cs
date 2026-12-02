namespace TutorialKit
{
    /// <summary>Which touches reach the game while a step runs.</summary>
    public enum InputPolicy
    {
        /// <summary>All of them: the tutorial only talks.</summary>
        Free = 0,

        /// <summary>None: a tap anywhere moves a dialogue on.</summary>
        BlockAll = 1,

        /// <summary>
        /// Only touches that start on the step's target. While the target can't be shown (hidden, off screen) every
        /// touch goes through, so the player can never be stuck behind the tutorial.
        /// </summary>
        TargetOnly = 2,
    }
}
