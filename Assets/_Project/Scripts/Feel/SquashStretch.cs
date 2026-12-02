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

            // A hard squash flattens to a sliver, never to nothing: a zero scale breaks the object's lighting.
            return new Vector3(side, scale * Mathf.Max(1f - squash, MinHeight), side);
        }

        /// <summary>The flattest a squash gets, as a share of the height.</summary>
        public const float MinHeight = 0.05f;
    }
}
