using SushiPanic.Domain.Tutorial;
using TutorialKit;

namespace SushiPanic.Game.Tutorial
{
    /// <summary>The Tutorial Kit keeps its progress in the game's save, through the tutorial service.</summary>
    internal sealed class TutorialProgressAdapter : ITutorialProgress
    {
        private readonly ITutorialService _tutorial;

        public TutorialProgressAdapter(ITutorialService tutorial) => _tutorial = tutorial;

        public bool IsChapterDone(string chapter) => _tutorial.IsChapterDone(chapter);

        public void MarkChapterDone(string chapter) => _tutorial.MarkChapterDone(chapter);

        public bool IsRevealed(string feature) => _tutorial.IsRevealed(feature);

        public void Reveal(string feature) => _tutorial.Reveal(feature);
    }
}
