using System;
using UnityEngine;

namespace SushiPanic.Feel
{
    /// <summary>How a <see cref="Shake"/> moves, as a config asset field.</summary>
    [Serializable]
    public struct ShakeTuning
    {
        [Tooltip("Peak offset, in metres for world objects or pixels for UI.")]
        [SerializeField, Min(0f)] private float _amplitude;

        [SerializeField, Min(0.1f)] private float _frequencyHz;
        [SerializeField, Min(0.01f)] private float _durationSeconds;

        public ShakeTuning(float amplitude, float frequencyHz, float durationSeconds)
        {
            _amplitude = amplitude;
            _frequencyHz = frequencyHz;
            _durationSeconds = durationSeconds;
        }

        public Shake Start() => Shake.Start(_amplitude, _frequencyHz, _durationSeconds);
    }
}
