namespace TutorialKit
{
    /// <summary>
    /// A line of dialogue the player taps through, alone or said by a character with a portrait and a name. Nothing
    /// reaches the game meanwhile: the tap only moves the dialogue on.
    /// </summary>
    public sealed class DialogueStep : TutorialStep
    {
        private readonly string _text;
        private readonly TutorialSpeaker _speaker;

        public DialogueStep(string text, TutorialSpeaker speaker = null)
        {
            _text = text;
            _speaker = speaker;
        }

        public DialoguePlacement Placement { get; set; } = DialoguePlacement.Bottom;

        public override void Enter(TutorialContext context)
        {
            context.Stage.SetInput(InputPolicy.BlockAll);
            context.Stage.ShowDialogue(new DialogueLine(_text, _speaker, Placement, waitsForTap: true));
        }

        public override bool Tick(TutorialContext context, float deltaTime) => context.Stage.ConsumeContinue();

        public override void Exit(TutorialContext context)
        {
            context.Stage.HideDialogue();
            context.Stage.SetInput(InputPolicy.Free);
        }
    }
}
