using System;

namespace SushiPanic.Feel
{
    /// <summary>
    /// A "no" shake: a sine wave whose amplitude decays to zero over the duration, so it always ends at rest.
    /// Deterministic on purpose, so the same rejection always reads the same. A plain struct: no allocations.
    /// </summary>
    public struct Shake
    {
        private float _amplitude;
        private float _frequency;
        private float _duration;
        private float _elapsed;

        public static Shake Start(float amplitude, float frequencyHz, float durationSeconds) => new Shake
        {
            _amplitude = amplitude,
            _frequency = frequencyHz,
            _duration = durationSeconds,
        };

        public bool IsRunning => _elapsed < _duration;

        /// <summary>Advances the shake and returns the offset at the new time: 0 once it has ended.</summary>
        public float Step(float deltaTime)
        {
            if (deltaTime > 0f)
            {
                _elapsed += deltaTime;
            }

            if (!IsRunning)
            {
                return 0f;
            }

            float decay = 1f - _elapsed / _duration;
            return _amplitude * decay * decay * MathF.Sin(2f * MathF.PI * _frequency * _elapsed);
        }
    }
}
