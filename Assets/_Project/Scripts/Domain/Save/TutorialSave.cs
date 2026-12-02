using System;

namespace SushiPanic.Domain.Save
{
    /// <summary>The tutorial's progress: the chapters done and the features revealed, by the ids the game gives them.</summary>
    [Serializable]
    public sealed class TutorialSave
    {
        /// <summary>A game from before the tutorial existed: every chapter counts as done and every feature as shown.</summary>
        public bool IsSkipped;

        public string[] Chapters = Array.Empty<string>();
        public string[] Features = Array.Empty<string>();
    }
}
