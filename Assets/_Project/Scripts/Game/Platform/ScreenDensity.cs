using UnityEngine;

namespace SushiPanic.Game.Platform
{
    /// <summary>Converts physical sizes to pixels, so touch thresholds feel the same on every screen density.</summary>
    public static class ScreenDensity
    {
        /// <summary>Used when the platform cannot report its DPI (some editors and emulators).</summary>
        public const float FallbackDpi = 160f;

        private const float MillimetresPerInch = 25.4f;

        public static float Dpi => Screen.dpi > 0f ? Screen.dpi : FallbackDpi;

        public static float MillimetresToPixels(float millimetres, float dpi) => millimetres * dpi / MillimetresPerInch;

        public static float PixelsToMillimetres(float pixels, float dpi) => pixels / dpi * MillimetresPerInch;
    }
}
