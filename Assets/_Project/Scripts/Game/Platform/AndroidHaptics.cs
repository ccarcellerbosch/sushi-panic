using System;
using SushiPanic.Game.Feedback;
using UnityEngine;

namespace SushiPanic.Game.Platform
{
    /// <summary>
    /// Vibrations through Android's <c>VibrationEffect</c>, with amplitude where the motor supports it (spec §13),
    /// instead of <c>Handheld.Vibrate</c>'s single long buzz. The effects and the JNI arguments are made once, so a
    /// play is one raw JNI call and allocates nothing.
    /// </summary>
    public sealed class AndroidHaptics : IHaptics
    {
        private const string VibrateSignature = "(Landroid/os/VibrationEffect;)V";

        // Kept alive for as long as the raw references below are used.
        private readonly AndroidJavaObject _vibrator;
        private readonly AndroidJavaObject[] _effects;

        private readonly IntPtr _vibrate;
        private readonly jvalue[][] _arguments;

        public AndroidHaptics()
        {
            using (var unityPlayer = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
            using (var activity = unityPlayer.GetStatic<AndroidJavaObject>("currentActivity"))
            {
                _vibrator = activity.Call<AndroidJavaObject>("getSystemService", "vibrator");
            }

            if (_vibrator == null || !_vibrator.Call<bool>("hasVibrator"))
            {
                throw new InvalidOperationException("The device has no vibrator.");
            }

            // In HapticCue order: a whisper for selection, taps for actions, double pulses for warnings and wins.
            using (var effect = new AndroidJavaClass("android.os.VibrationEffect"))
            {
                _effects = new[]
                {
                    OneShot(effect, 8, 50),
                    OneShot(effect, 14, 100),
                    OneShot(effect, 24, 180),
                    Pulses(effect, new long[] { 0, 30, 60, 40 }, new[] { 0, 210, 0, 255 }),
                    Pulses(effect, new long[] { 0, 18, 45, 30 }, new[] { 0, 130, 0, 230 }),
                };
            }

            _vibrate = AndroidJNIHelper.GetMethodID(_vibrator.GetRawClass(), "vibrate", VibrateSignature);
            _arguments = new jvalue[_effects.Length][];
            for (int cue = 0; cue < _effects.Length; cue++)
            {
                _arguments[cue] = new[] { new jvalue { l = _effects[cue].GetRawObject() } };
            }
        }

        public void Play(HapticCue cue) => AndroidJNI.CallVoidMethod(_vibrator.GetRawObject(), _vibrate, _arguments[(int)cue]);

        private static AndroidJavaObject OneShot(AndroidJavaClass effect, long milliseconds, int amplitude) =>
            effect.CallStatic<AndroidJavaObject>("createOneShot", milliseconds, amplitude);

        private static AndroidJavaObject Pulses(AndroidJavaClass effect, long[] timings, int[] amplitudes) =>
            effect.CallStatic<AndroidJavaObject>("createWaveform", timings, amplitudes, -1);
    }
}
