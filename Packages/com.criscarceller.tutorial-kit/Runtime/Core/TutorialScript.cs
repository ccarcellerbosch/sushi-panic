using System;
using System.Collections.Generic;

namespace TutorialKit
{
    /// <summary>
    /// A whole tutorial: its chapters, in the order they run. Written in code by the game, for example
    /// <code>
    /// var script = new TutorialScript();
    /// script.Chapter("cook")
    ///     .Dialogue("Welcome!", chef)
    ///     .Point(counter, HasTwoDishes, "Tap the counter to cook");
    /// script.Chapter("upgrade", startsWhen: CanAffordAnUpgrade)
    ///     .Reveal("upgrades")
    ///     .Point(upgradeButton, upgraded, "Buy an upgrade");
    /// </code>
    /// </summary>
    public sealed class TutorialScript
    {
        private readonly List<TutorialChapter> _chapters = new List<TutorialChapter>();

        public IReadOnlyList<TutorialChapter> Chapters => _chapters;

        /// <param name="id">Saved once the chapter is done, so it must stay the same from one version to the next.</param>
        /// <param name="startsWhen">Holds the chapter back until it is true; it starts at once when null.</param>
        public TutorialChapter Chapter(string id, Func<bool> startsWhen = null)
        {
            if (string.IsNullOrEmpty(id))
            {
                throw new ArgumentException("A chapter needs an id, to be saved by.", nameof(id));
            }

            foreach (TutorialChapter chapter in _chapters)
            {
                if (chapter.Id == id)
                {
                    throw new ArgumentException($"There is already a chapter '{id}'.", nameof(id));
                }
            }

            var added = new TutorialChapter(id, startsWhen);
            _chapters.Add(added);
            return added;
        }
    }
}
