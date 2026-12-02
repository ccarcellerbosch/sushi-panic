using System;
using SushiPanic.Feel;
using UnityEngine;

namespace SushiPanic.Game.Feedback
{
    /// <summary>How a station reacts to taps: a squash when it spawns, a shake when it refuses (spec §12).</summary>
    [Serializable]
    public sealed class StationFeel : FeelGroup
    {
        [SerializeField] private float _squashImpulse = 7f;
        [SerializeField] private SpringTuning _squash = new SpringTuning(5f, 0.3f);
        [Tooltip("How much the sides bulge for each unit of vertical squash (volume preservation).")]
        [SerializeField, Range(0f, 1f)] private float _squashBulge = 0.5f;
        [SerializeField] private ShakeTuning _no = new ShakeTuning(0.08f, 10f, 0.35f);

        [Header("Chef at work, while the station charges")]
        [SerializeField, Min(0.1f)] private float _chefWorkHz = 2.2f;
        [SerializeField, Min(0f)] private float _chefBobMetres = 0.035f;
        [SerializeField, Min(0f)] private float _chefNodDegrees = 8f;

        public float SquashImpulse => IsCalm ? 0f : _squashImpulse;
        public SpringTuning Squash => _squash;
        public float SquashBulge => _squashBulge;
        public ShakeTuning No => IsCalm ? Still : _no;
        public float ChefWorkHz => _chefWorkHz;
        public float ChefBobMetres => IsCalm ? 0f : _chefBobMetres;
        public float ChefNodDegrees => IsCalm ? 0f : _chefNodDegrees;
    }
}
