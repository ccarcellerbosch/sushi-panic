using System;
using UnityEngine;

namespace SushiPanic.Game.Feedback
{
    /// <summary>How customer cats move (spec §11): a hopping walk, idle breathing, eating and a happy bounce.</summary>
    [Serializable]
    public sealed class CatFeel : FeelGroup
    {
        [Header("Walk")]
        [SerializeField, Min(0.1f)] private float _walkSpeedMetresPerSecond = 1.4f;
        [Tooltip("Ground covered by one hop.")]
        [SerializeField, Min(0.05f)] private float _stepLengthMetres = 0.35f;
        [SerializeField, Min(0f)] private float _hopHeightMetres = 0.08f;
        [Tooltip("Stretch at the top of a hop and squash on landing, as a fraction of the height.")]
        [SerializeField, Range(0f, 0.5f)] private float _hopSquash = 0.12f;
        [SerializeField, Min(1f)] private float _turnSharpness = 12f;

        [Header("Seated")]
        [SerializeField, Range(0f, 0.2f)] private float _breathe = 0.03f;
        [SerializeField, Min(0.1f)] private float _breathePeriodSeconds = 2.4f;
        [SerializeField, Min(0.1f)] private float _eatSeconds = 1.4f;
        [SerializeField, Min(0.1f)] private float _eatBitesPerSecond = 4f;
        [SerializeField, Range(0f, 0.3f)] private float _eatBob = 0.08f;
        [SerializeField, Min(0.1f)] private float _cheerSeconds = 0.8f;
        [SerializeField, Min(1)] private int _cheerHops = 2;
        [SerializeField, Min(0f)] private float _cheerHeightMetres = 0.18f;

        public float WalkSpeedMetresPerSecond => _walkSpeedMetresPerSecond;
        public float StepLengthMetres => _stepLengthMetres;
        public float HopHeightMetres => IsCalm ? 0f : _hopHeightMetres;
        public float HopSquash => IsCalm ? 0f : _hopSquash;
        public float TurnSharpness => _turnSharpness;
        public float Breathe => IsCalm ? 0f : _breathe;
        public float BreathePeriodSeconds => _breathePeriodSeconds;
        public float EatSeconds => _eatSeconds;
        public float EatBitesPerSecond => _eatBitesPerSecond;
        public float EatBob => IsCalm ? 0f : _eatBob;
        public float CheerSeconds => _cheerSeconds;
        public int CheerHops => _cheerHops;
        public float CheerHeightMetres => IsCalm ? 0f : _cheerHeightMetres;
    }
}
