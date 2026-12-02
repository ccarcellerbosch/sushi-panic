using System;
using SushiPanic.Game.Feedback;
using UnityEngine;

namespace SushiPanic.Game.Platform
{
    /// <summary>Picks the vibrations of this device: Android's, or none where there is no motor to drive.</summary>
    public static class Haptics
    {
        public static IHaptics Create()
        {
            if (Application.platform != RuntimePlatform.Android)
            {
                return new NoHaptics();
            }

            // VibrationEffect needs Android 8; an older phone, or one without a vibrator, plays the game silently.
            try
            {
                return new AndroidHaptics();
            }
            catch (Exception exception)
            {
                Debug.LogWarning("[Haptics] No vibration on this device: " + exception.Message);
                return new NoHaptics();
            }
        }

        private sealed class NoHaptics : IHaptics
        {
            public void Play(HapticCue cue)
            {
                // Nothing to vibrate.
            }
        }
    }
}
