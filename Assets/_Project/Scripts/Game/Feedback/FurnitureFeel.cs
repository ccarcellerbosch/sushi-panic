using System;
using SushiPanic.Feel;
using UnityEngine;

namespace SushiPanic.Game.Feedback
{
    /// <summary>
    /// How furniture moves (spec §12): it follows the finger a little above the floor while dragged, drops in with a
    /// squash when placed, and the maneki-neko waves its paw at every new customer.
    /// </summary>
    [Serializable]
    public sealed class FurnitureFeel : FeelGroup
    {
        [Tooltip("Height above the floor while a piece is dragged, in metres.")]
        [SerializeField, Min(0f)] private float _liftMetres = 0.25f;
        [Tooltip("How quickly a dragged piece catches up with its cell.")]
        [SerializeField, Min(1f)] private float _followSharpness = 22f;
        [Tooltip("A placed piece falls from this high, in metres.")]
        [SerializeField, Min(0f)] private float _dropMetres = 0.45f;
        [SerializeField, Min(0.01f)] private float _dropSeconds = 0.16f;
        [SerializeField] private float _landingSquashImpulse = 6f;
        [SerializeField] private SpringTuning _squash = new SpringTuning(4.5f, 0.32f);
        [SerializeField, Range(0f, 1f)] private float _squashBulge = 0.5f;

        [Header("Maneki-neko")]
        [Tooltip("Paw swing kick, in degrees per second.")]
        [SerializeField] private float _waveImpulse = 700f;
        [SerializeField] private SpringTuning _wave = new SpringTuning(2.2f, 0.12f);

        public float LiftMetres => IsCalm ? 0f : _liftMetres;
        public float FollowSharpness => IsCalm ? Instant : _followSharpness;
        public float DropMetres => IsCalm ? 0f : _dropMetres;
        public float DropSeconds => _dropSeconds;
        public float LandingSquashImpulse => IsCalm ? 0f : _landingSquashImpulse;
        public SpringTuning Squash => IsCalm ? Settled : _squash;
        public float SquashBulge => _squashBulge;
        public float WaveImpulse => IsCalm ? 0f : _waveImpulse;
        public SpringTuning Wave => _wave;
    }
}
