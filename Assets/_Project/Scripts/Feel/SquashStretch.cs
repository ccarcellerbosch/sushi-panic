using UnityEngine;

namespace SushiPanic.Feel
{
    /// <summary>Squash and stretch that keeps the volume roughly constant: what the height loses, the sides gain.</summary>
    public static class SquashStretch
    {
        /// <param name="scale">Uniform scale before the squash.</param>
        /// <param name="squash">0 at rest; positive flattens, negative stretches. Usually a spring's value.</param>
        /// <param name="bulge">How much the sides grow for each unit of squash: 0.5 is a good start.</param>
        public static Vector3 Scale(float scale, float squash, float bulge)
        {
            float side = scale * (1f + squash * bulge);
            return new Vector3(side, scale * (1f - squash), side);
        }
    }
}
