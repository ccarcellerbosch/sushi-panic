using UnityEngine;

namespace SushiPanic.Game.Interaction
{
    /// <summary>What gesture routing needs from the camera. Positions are in screen pixels.</summary>
    public interface ICameraController
    {
        void BeginPan();

        /// <param name="deltaTime">Seconds since the previous pan step, used for inertia; 0 skips velocity tracking.</param>
        void PanByScreen(Vector2 from, Vector2 to, float deltaTime);

        void EndPan();

        /// <summary>Stops inertia and any running camera animation.</summary>
        void StopMotion();

        /// <param name="factor">Above 1 zooms in. The ground point under the anchor stays fixed.</param>
        void ZoomAt(float factor, Vector2 screenAnchor);
    }
}
