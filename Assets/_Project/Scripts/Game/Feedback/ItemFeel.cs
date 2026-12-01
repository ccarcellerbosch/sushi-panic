using System;
using SushiPanic.Feel;
using UnityEngine;

namespace SushiPanic.Game.Feedback
{
    /// <summary>How merge items move: picked, dragged, dropped, spawned, merged and sold (spec §12).</summary>
    [Serializable]
    public sealed class ItemFeel
    {
        [Header("Pick and drag")]
        [SerializeField, Min(0f)] private float _liftMetres = 0.3f;
        [SerializeField, Min(1f)] private float _pickedScale = 1.2f;
        [Tooltip("How tightly a dragged item follows the finger, per second.")]
        [SerializeField, Min(1f)] private float _followSharpness = 30f;
        [SerializeField, Min(0f)] private float _tiltDegreesPerMetrePerSecond = 5f;
        [SerializeField, Range(0f, 45f)] private float _maxTiltDegrees = 16f;
        [SerializeField, Min(1f)] private float _tiltSharpness = 14f;

        [Header("Springs")]
        [Tooltip("Moves between cells and the elastic return after an invalid drop.")]
        [SerializeField] private SpringTuning _settle = new SpringTuning(4.5f, 0.5f);
        [SerializeField] private SpringTuning _scale = new SpringTuning(6f, 0.45f);
        [SerializeField] private SpringTuning _squash = new SpringTuning(5f, 0.3f);
        [Tooltip("How much the sides bulge for each unit of vertical squash (volume preservation).")]
        [SerializeField, Range(0f, 1f)] private float _squashBulge = 0.5f;

        [Header("Spawn, merge and sell")]
        [Tooltip("Height above the board where spawned items appear, at the station's output.")]
        [SerializeField, Min(0f)] private float _spawnHeightMetres = 0.9f;
        [SerializeField] private ArcTuning _spawnArc = new ArcTuning(0.7f, 0.38f, EaseKind.OutQuad);
        [SerializeField] private float _landSquashImpulse = 5f;
        [SerializeField] private ArcTuning _mergePull = new ArcTuning(0.05f, 0.09f, EaseKind.InCubic);
        [SerializeField, Range(0.1f, 1f)] private float _mergePopStartScale = 0.55f;
        [SerializeField] private SpringTuning _mergePop = new SpringTuning(5f, 0.3f);
        [SerializeField] private ArcTuning _sellArc = new ArcTuning(0.6f, 0.3f, EaseKind.OutQuad);
        [Tooltip("A served item flies from the board to the customer.")]
        [SerializeField] private ArcTuning _serveArc = new ArcTuning(0.9f, 0.45f, EaseKind.OutQuad);

        [Header("Hints and refusals")]
        [Tooltip("Scale punch on items that would merge with the one just picked.")]
        [SerializeField] private float _matchPulseImpulse = 3f;
        [Tooltip("Scale punch on the item under a dragged item when they would merge.")]
        [SerializeField] private float _hoverWobbleImpulse = 4f;
        [SerializeField] private ShakeTuning _no = new ShakeTuning(0.06f, 9f, 0.35f);

        public float LiftMetres => _liftMetres;
        public float PickedScale => _pickedScale;
        public float FollowSharpness => _followSharpness;
        public float TiltDegreesPerMetrePerSecond => _tiltDegreesPerMetrePerSecond;
        public float MaxTiltDegrees => _maxTiltDegrees;
        public float TiltSharpness => _tiltSharpness;
        public SpringTuning Settle => _settle;
        public SpringTuning Scale => _scale;
        public SpringTuning Squash => _squash;
        public float SquashBulge => _squashBulge;
        public float SpawnHeightMetres => _spawnHeightMetres;
        public ArcTuning SpawnArc => _spawnArc;
        public float LandSquashImpulse => _landSquashImpulse;
        public ArcTuning MergePull => _mergePull;
        public float MergePopStartScale => _mergePopStartScale;
        public SpringTuning MergePop => _mergePop;
        public ArcTuning SellArc => _sellArc;
        public ArcTuning ServeArc => _serveArc;
        public float MatchPulseImpulse => _matchPulseImpulse;
        public float HoverWobbleImpulse => _hoverWobbleImpulse;
        public ShakeTuning No => _no;
    }
}
