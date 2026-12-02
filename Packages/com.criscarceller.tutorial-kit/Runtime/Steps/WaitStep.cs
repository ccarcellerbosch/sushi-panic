namespace TutorialKit
{
    /// <summary>
    /// Waits until the game reaches a state or fires an event, such as "a customer sat down" or "the coins landed",
    /// with an optional caption. The game stays playable by default.
    /// </summary>
    public sealed class WaitStep : TutorialStep
    {
        private readonly StepGoal _until;

        public WaitStep(StepGoal until) => _until = until;

        public string Caption { get; set; }

        public TutorialSpeaker Speaker { get; set; }

        public InputPolicy Input { get; set; } = InputPolicy.Free;

        public DialoguePlacement Placement { get; set; } = DialoguePlacement.Auto;

        public override void Enter(TutorialContext context)
        {
            _until.Arm();
            context.Stage.SetInput(Input);
            if (Caption != null)
            {
                context.Stage.ShowDialogue(new DialogueLine(Caption, Speaker, Placement, waitsForTap: false));
            }
        }

        public override bool Tick(TutorialContext context, float deltaTime) => _until.IsMet;

        public override void Exit(TutorialContext context)
        {
            if (Caption != null)
            {
                context.Stage.HideDialogue();
            }

            context.Stage.SetInput(InputPolicy.Free);
        }
    }
}
