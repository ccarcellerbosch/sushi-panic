using System;

namespace SushiPanic.Feel
{
    /// <summary>
    /// Damped spring (value + velocity) solved with implicit Euler, so it stays stable at any frame time,
    /// including frame spikes on mobile. A plain struct: no allocations, safe to keep thousands of them.
    /// </summary>
    /// <remarks>
    /// <paramref name="frequency"/> is the oscillation frequency in Hz; <paramref name="dampingRatio"/> is
    /// 0 for endless bouncing, below 1 for overshoot ("juicy"), and 1 for the fastest motion with no overshoot.
    /// </remarks>
    public struct Spring
    {
        public float Value;
        public float Velocity;

        public Spring(float value)
        {
            Value = value;
            Velocity = 0f;
        }

        public void Step(float target, float frequency, float dampingRatio, float deltaTime)
        {
            if (deltaTime <= 0f)
            {
                return;
            }

            float omega = 2f * MathF.PI * frequency;
            float f = 1f + 2f * deltaTime * dampingRatio * omega;
            float omegaSqr = omega * omega;
            float hOmegaSqr = deltaTime * omegaSqr;
            float hhOmegaSqr = deltaTime * hOmegaSqr;
            float inverseDeterminant = 1f / (f + hhOmegaSqr);

            float nextValue = (f * Value + deltaTime * Velocity + hhOmegaSqr * target) * inverseDeterminant;
            float nextVelocity = (Velocity + hOmegaSqr * (target - Value)) * inverseDeterminant;

            Value = nextValue;
            Velocity = nextVelocity;
        }

        public void Step(float target, SpringTuning tuning, float deltaTime) =>
            Step(target, tuning.FrequencyHz, tuning.DampingRatio, deltaTime);

        /// <summary>Adds instant velocity, e.g. a punch when something is tapped.</summary>
        public void Impulse(float velocity) => Velocity += velocity;

        public bool IsSettled(float target, float tolerance = 1e-4f) =>
            MathF.Abs(Value - target) < tolerance && MathF.Abs(Velocity) < tolerance * 10f;
    }
}
