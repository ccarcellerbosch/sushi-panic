namespace TutorialKit
{
    /// <summary>A pause, so an animation can play out before the next step talks over it. Touches are held meanwhile.</summary>
    public sealed class DelayStep : TutorialStep
    {
        private readonly float _seconds;
        private float _elapsed;

        public DelayStep(float seconds) => _seconds = seconds;

        public InputPolicy Input { get; set; } = InputPolicy.BlockAll;

        public override void Enter(TutorialContext context)
        {
            _elapsed = 0f;
            context.Stage.SetInput(Input);
        }

        public override bool Tick(TutorialContext context, float deltaTime)
        {
            _elapsed += deltaTime;
            return _elapsed >= _seconds;
        }

        public override void Exit(TutorialContext context) => context.Stage.SetInput(InputPolicy.Free);
    }
}
