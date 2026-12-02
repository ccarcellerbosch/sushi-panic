namespace TutorialKit
{
    /// <summary>The few easing curves the overlay animates with, so the kit depends on nothing of the game's.</summary>
    internal static class KitEase
    {
        private const float BackOvershoot = 1.70158f;

        /// <summary>Overshoots a little past 1 and settles back: a pop.</summary>
        public static float OutBack(float t)
        {
            float u = t - 1f;
            return 1f + (BackOvershoot + 1f) * u * u * u + BackOvershoot * u * u;
        }

        public static float SmoothStep(float t) => t * t * (3f - 2f * t);
    }
}
