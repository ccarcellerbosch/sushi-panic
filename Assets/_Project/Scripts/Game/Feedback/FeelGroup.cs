using System;
using SushiPanic.Feel;

namespace SushiPanic.Game.Feedback
{
    /// <summary>
    /// A group of feel numbers that can go calm: with the juice toggle off (spec §12), it hands out flat values, so
    /// things still move where they must but without lift, squash, overshoot, shake or arc. The groups live in the
    /// <see cref="FeelConfig"/> asset and views keep references to them, so the switch reaches every view at once.
    /// </summary>
    [Serializable]
    public abstract class FeelGroup
    {
        /// <summary>Sharp enough to arrive within a frame: a smoothed follow becomes a plain one.</summary>
        protected const float Instant = 1000f;

        /// <summary>Stiff and critically damped: settles at once, without overshoot.</summary>
        protected static readonly SpringTuning Settled = new SpringTuning(12f, 1f);

        /// <summary>A shake that is over before it starts.</summary>
        protected static readonly ShakeTuning Still = new ShakeTuning(0f, 1f, 0f);

        [NonSerialized] private bool _isCalm;

        protected bool IsCalm => _isCalm;

        internal void SetCalm(bool isCalm) => _isCalm = isCalm;

        /// <summary>The same journey, in the same time, along a straight line at constant speed.</summary>
        protected static ArcTuning Straight(ArcTuning arc) => new ArcTuning(0f, arc.DurationSeconds, EaseKind.Linear);
    }
}
