namespace TutorialKit
{
    /// <summary>
    /// One beat of a chapter. A new kind of step is a subclass: <see cref="Enter"/> sets the stage up,
    /// <see cref="Tick"/> runs every frame until it returns true, and <see cref="Exit"/> takes down what Enter put up.
    /// </summary>
    /// <remarks>
    /// The runner calls Tick again in the frame a step starts, so a step whose goal is already met ends at once and
    /// several instant steps (reveals, actions) run in a single frame.
    /// </remarks>
    public abstract class TutorialStep
    {
        public virtual void Enter(TutorialContext context)
        {
        }

        /// <returns>True once the step is over.</returns>
        public abstract bool Tick(TutorialContext context, float deltaTime);

        public virtual void Exit(TutorialContext context)
        {
        }
    }
}
