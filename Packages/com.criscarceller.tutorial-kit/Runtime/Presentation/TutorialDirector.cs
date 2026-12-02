using UnityEngine;

namespace TutorialKit
{
    /// <summary>Plays a tutorial script on an overlay and ticks it every frame until it is finished; then it sleeps.</summary>
    public sealed class TutorialDirector : MonoBehaviour
    {
        [SerializeField] private TutorialOverlay _overlay;

        private TutorialRunner _runner;

        /// <summary>The runner playing, to follow its chapters; null until <see cref="Play"/>.</summary>
        public TutorialRunner Runner => _runner;

        /// <summary>Hides the features not revealed yet and starts at the first chapter not done.</summary>
        public TutorialRunner Play(TutorialScript script, ITutorialProgress progress)
        {
            _overlay.ApplyReveals(progress);
            _runner = new TutorialRunner(script, _overlay, progress);
            enabled = !_runner.IsFinished;
            return _runner;
        }

        private void Update()
        {
            if (_runner == null)
            {
                enabled = false;
                return;
            }

            _runner.Tick(Time.unscaledDeltaTime);
            enabled = !_runner.IsFinished;
        }
    }
}
