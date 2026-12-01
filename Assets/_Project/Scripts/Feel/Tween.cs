namespace SushiPanic.Feel
{
    /// <summary>
    /// Progress of a motion with a fixed duration: a timer that reports normalised, eased time. What moves is up to
    /// the caller, so one tween can drive a position, a colour and a scale at once. A plain struct: no allocations.
    /// </summary>
    public struct Tween
    {
        private float _duration;
        private float _elapsed;

        public static Tween Start(float durationSeconds) => new Tween { _duration = durationSeconds };

        /// <summary>A tween that has not started, or has run its full duration.</summary>
        public bool IsRunning => _elapsed < _duration;

        /// <summary>Normalised time in [0, 1]. A zero-length tween is complete at once.</summary>
        public float Progress => _duration > 0f ? (_elapsed < _duration ? _elapsed / _duration : 1f) : 1f;

        /// <summary>Advances the timer and returns the new <see cref="Progress"/>.</summary>
        public float Step(float deltaTime)
        {
            if (deltaTime > 0f)
            {
                _elapsed += deltaTime;
            }

            return Progress;
        }

        public float Eased(EaseKind kind) => Ease.Evaluate(kind, Progress);
    }
}
