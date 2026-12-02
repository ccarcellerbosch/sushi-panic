namespace TutorialKit
{
    /// <summary>
    /// Where steps show themselves. <see cref="TutorialOverlay"/> is the uGUI stage; a game with another UI can write
    /// its own, and tests use a fake.
    /// </summary>
    public interface ITutorialStage
    {
        /// <summary>Which touches reach the game. With <see cref="InputPolicy.TargetOnly"/>, only those on <paramref name="allowed"/>.</summary>
        void SetInput(InputPolicy policy, ITutorialTarget allowed = null);

        void ShowDialogue(DialogueLine line);

        void HideDialogue();

        /// <summary>
        /// True once for each tap that should move a dialogue on. A tap while the line is still being written finishes
        /// the line instead, so nobody skips text they haven't read.
        /// </summary>
        bool ConsumeContinue();

        /// <param name="dragTo">Where a <see cref="PointerGesture.Drag"/> ends; unused for a tap.</param>
        void ShowPointer(PointerGesture gesture, ITutorialTarget target, ITutorialTarget dragTo = null);

        void HidePointer();

        /// <summary>Shows the objects of a feature that was hidden until now, with a pop.</summary>
        void Reveal(string feature);
    }
}
