using System;
using UnityEngine;

namespace SushiPanic.Feel
{
    /// <summary>
    /// Exponential smoothing toward a moving target, independent of frame rate: two half frames give the same result
    /// as one full frame. Higher sharpness follows more tightly. Use it for following; use a <see cref="Spring"/> when
    /// the motion should overshoot.
    /// </summary>
    public static class Damp
    {
        /// <summary>The fraction of the remaining distance covered in <paramref name="deltaTime"/>.</summary>
        public static float Factor(float sharpness, float deltaTime) => 1f - MathF.Exp(-sharpness * deltaTime);

        public static float Toward(float current, float target, float sharpness, float deltaTime) =>
            current + (target - current) * Factor(sharpness, deltaTime);

        public static Vector3 Toward(Vector3 current, Vector3 target, float sharpness, float deltaTime) =>
            Vector3.LerpUnclamped(current, target, Factor(sharpness, deltaTime));
    }
}
