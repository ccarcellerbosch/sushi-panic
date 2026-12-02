using System;
using UnityEngine;

namespace TutorialKit
{
    /// <summary>
    /// A target the game finds itself, for example whichever upgrade button is the cheapest right now:
    /// <c>new CustomTarget((out Rect rect) => buttons[Cheapest()].TryGetScreenRect(out rect))</c>.
    /// </summary>
    public sealed class CustomTarget : ITutorialTarget
    {
        private readonly ScreenRectSource _source;

        public CustomTarget(ScreenRectSource source) => _source = source ?? throw new ArgumentNullException(nameof(source));

        public bool TryGetScreenRect(out Rect screenRect) => _source(out screenRect);
    }
}
