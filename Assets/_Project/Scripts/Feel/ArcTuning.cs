using System;
using UnityEngine;

namespace SushiPanic.Feel
{
    /// <summary>How a thrown object travels along an <see cref="Arc"/>, as a config asset field.</summary>
    [Serializable]
    public struct ArcTuning
    {
        [Tooltip("Peak height above the straight line between the ends, in metres.")]
        [SerializeField, Min(0f)] private float _heightMetres;

        [SerializeField, Min(0.01f)] private float _durationSeconds;
        [SerializeField] private EaseKind _ease;

        public ArcTuning(float heightMetres, float durationSeconds, EaseKind ease)
        {
            _heightMetres = heightMetres;
            _durationSeconds = durationSeconds;
            _ease = ease;
        }

        public float HeightMetres => _heightMetres;
        public float DurationSeconds => _durationSeconds;
        public EaseKind Ease => _ease;
    }
}
