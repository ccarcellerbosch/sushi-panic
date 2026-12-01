using System;
using UnityEngine;

namespace SushiPanic.Feel
{
    /// <summary>How a <see cref="Spring"/> moves, as a config asset field.</summary>
    [Serializable]
    public struct SpringTuning
    {
        [Tooltip("Oscillation frequency in Hz. Higher is snappier.")]
        [SerializeField, Min(0.1f)] private float _frequencyHz;

        [Tooltip("0 bounces forever, below 1 overshoots, 1 is the fastest motion with no overshoot.")]
        [SerializeField, Range(0f, 1f)] private float _dampingRatio;

        public SpringTuning(float frequencyHz, float dampingRatio)
        {
            _frequencyHz = frequencyHz;
            _dampingRatio = dampingRatio;
        }

        public float FrequencyHz => _frequencyHz;
        public float DampingRatio => _dampingRatio;
    }
}
