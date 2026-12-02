namespace TutorialKit
{
    /// <summary>
    /// Points at something to tap, or mimes a drag from one target to another, until the goal is met. Only touches on
    /// the target reach the game by default. A caption turns it into a pointer with dialogue.
    /// </summary>
    public sealed class PointerStep : TutorialStep
    {
        private readonly ITutorialTarget _target;
        private readonly ITutorialTarget _dragTo;
        private readonly StepGoal _until;

        public PointerStep(ITutorialTarget target, StepGoal until)
            : this(target, null, until)
        {
        }

        /// <param name="dragTo">Where to drag the target; null for a tap.</param>
        public PointerStep(ITutorialTarget target, ITutorialTarget dragTo, StepGoal until)
        {
            _target = target ?? throw new System.ArgumentNullException(nameof(target));
            _dragTo = dragTo;
            _until = until;
        }

        /// <summary>Shown beside the pointer, without waiting for a tap; none when null.</summary>
        public string Caption { get; set; }

        public TutorialSpeaker Speaker { get; set; }

        /// <summary>
        /// <see cref="InputPolicy.TargetOnly"/> by default. <see cref="InputPolicy.Free"/> suits a step that needs the
        /// whole screen, such as "move the piece where you like, then tap Done".
        /// </summary>
        public InputPolicy Input { get; set; } = InputPolicy.TargetOnly;

        public DialoguePlacement Placement { get; set; } = DialoguePlacement.Auto;

        private PointerGesture Gesture => _dragTo != null ? PointerGesture.Drag : PointerGesture.Tap;

        public override void Enter(TutorialContext context)
        {
            _until.Arm();
            context.Stage.SetInput(Input, _target);
            context.Stage.ShowPointer(Gesture, _target, _dragTo);
            if (Caption != null)
            {
                context.Stage.ShowDialogue(new DialogueLine(Caption, Speaker, Placement, waitsForTap: false));
            }
        }

        public override bool Tick(TutorialContext context, float deltaTime) => _until.IsMet;

        public override void Exit(TutorialContext context)
        {
            context.Stage.HidePointer();
            if (Caption != null)
            {
                context.Stage.HideDialogue();
            }

            context.Stage.SetInput(InputPolicy.Free);
        }
    }
}
