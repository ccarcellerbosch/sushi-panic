using System;

namespace SushiPanic.Feel
{
    /// <summary>
    /// Easing functions on normalised time. Every curve maps 0 to 0 and 1 to 1; the Back curves overshoot in between.
    /// Input outside [0, 1] is clamped, so a tween that overruns its duration lands exactly on the end value.
    /// </summary>
    public static class Ease
    {
        /// <summary>How far the Back curves overshoot. 1.70158 gives the classic 10 % overshoot.</summary>
        public const float BackOvershoot = 1.70158f;

        public static float Evaluate(EaseKind kind, float t)
        {
            t = Clamp01(t);
            switch (kind)
            {
                case EaseKind.OutQuad: return OutQuad(t);
                case EaseKind.OutCubic: return OutCubic(t);
                case EaseKind.InCubic: return t * t * t;
                case EaseKind.InOutSine: return InOutSine(t);
                case EaseKind.OutBack: return OutBack(t);
                case EaseKind.InBack: return InBack(t);
                default: return t;
            }
        }

        public static float OutQuad(float t) => 1f - (1f - t) * (1f - t);

        public static float OutCubic(float t)
        {
            float inverse = 1f - t;
            return 1f - inverse * inverse * inverse;
        }

        public static float InOutSine(float t) => 0.5f - 0.5f * MathF.Cos(MathF.PI * t);

        public static float OutBack(float t)
        {
            float shifted = t - 1f;
            return 1f + shifted * shifted * ((BackOvershoot + 1f) * shifted + BackOvershoot);
        }

        public static float InBack(float t) => t * t * ((BackOvershoot + 1f) * t - BackOvershoot);

        private static float Clamp01(float t) => t < 0f ? 0f : t > 1f ? 1f : t;
    }
}
