using System;

namespace TutorialKit
{
    /// <summary>The saved form of <see cref="TutorialProgress"/>.</summary>
    [Serializable]
    public sealed class TutorialProgressData
    {
        public string[] Chapters = Array.Empty<string>();
        public string[] Features = Array.Empty<string>();
    }
}
