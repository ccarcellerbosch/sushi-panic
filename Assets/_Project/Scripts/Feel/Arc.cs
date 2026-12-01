using UnityEngine;

namespace SushiPanic.Feel
{
    /// <summary>A parabolic hop between two points, for things that are thrown: spawned items, sold items, coins.</summary>
    public static class Arc
    {
        /// <summary>
        /// The point at normalised time <paramref name="t"/>. The path peaks <paramref name="height"/> above the
        /// straight line between the ends, halfway along.
        /// </summary>
        public static Vector3 Evaluate(Vector3 from, Vector3 to, float height, float t)
        {
            Vector3 point = Vector3.LerpUnclamped(from, to, t);
            point.y += 4f * height * t * (1f - t);
            return point;
        }
    }
}
