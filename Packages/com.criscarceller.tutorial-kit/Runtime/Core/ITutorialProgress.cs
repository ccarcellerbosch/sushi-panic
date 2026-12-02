namespace TutorialKit
{
    /// <summary>
    /// What the tutorial remembers between sessions: the chapters done and the features revealed. The game decides
    /// where it lives (usually its own save); <see cref="TutorialProgress"/> is a ready-made in-memory one.
    /// </summary>
    public interface ITutorialProgress
    {
        bool IsChapterDone(string chapter);

        void MarkChapterDone(string chapter);

        bool IsRevealed(string feature);

        void Reveal(string feature);
    }
}
