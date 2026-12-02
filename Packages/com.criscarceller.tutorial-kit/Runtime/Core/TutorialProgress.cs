using System;
using System.Collections.Generic;
using System.Linq;

namespace TutorialKit
{
    /// <summary>Progress kept in memory, which <see cref="ToData"/> turns into a plain object for any JSON serializer.</summary>
    public sealed class TutorialProgress : ITutorialProgress
    {
        private readonly HashSet<string> _chapters = new HashSet<string>(StringComparer.Ordinal);
        private readonly HashSet<string> _features = new HashSet<string>(StringComparer.Ordinal);

        public TutorialProgress()
        {
        }

        public TutorialProgress(TutorialProgressData data)
        {
            if (data == null)
            {
                throw new ArgumentNullException(nameof(data));
            }

            _chapters.UnionWith(data.Chapters ?? Array.Empty<string>());
            _features.UnionWith(data.Features ?? Array.Empty<string>());
        }

        public bool IsChapterDone(string chapter) => _chapters.Contains(chapter);

        public void MarkChapterDone(string chapter) => _chapters.Add(chapter);

        public bool IsRevealed(string feature) => _features.Contains(feature);

        public void Reveal(string feature) => _features.Add(feature);

        public TutorialProgressData ToData() => new TutorialProgressData
        {
            Chapters = _chapters.OrderBy(id => id, StringComparer.Ordinal).ToArray(),
            Features = _features.OrderBy(id => id, StringComparer.Ordinal).ToArray(),
        };
    }
}
