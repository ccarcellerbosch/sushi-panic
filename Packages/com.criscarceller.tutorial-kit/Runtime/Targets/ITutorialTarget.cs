using UnityEngine;

namespace TutorialKit
{
    /// <summary>
    /// Something a step points at and lets touches through to: a UI element, a point in the world, or anything the
    /// game can find on screen. Asked every frame, so it can follow what moves and must not allocate.
    /// </summary>
    public interface ITutorialTarget
    {
        /// <summary>Where the target is, in screen pixels; false while it can't be shown (hidden, gone, behind the camera).</summary>
        bool TryGetScreenRect(out Rect screenRect);
    }
}
