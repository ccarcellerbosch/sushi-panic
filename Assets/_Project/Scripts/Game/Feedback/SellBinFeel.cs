using System;
using SushiPanic.Feel;
using UnityEngine;

namespace SushiPanic.Game.Feedback
{
    /// <summary>How the sell bin answers a dragged item: it grows while the finger is over it and gulps a sale.</summary>
    [Serializable]
    public sealed class SellBinFeel : FeelGroup
    {
        [SerializeField, Min(1f)] private float _hoverScale = 1.15f;
        [SerializeField] private SpringTuning _scale = new SpringTuning(6f, 0.4f);
        [SerializeField] private float _swallowImpulse = 6f;
        [Tooltip("Extra margin around the bin that still counts as a drop on it, in metres.")]
        [SerializeField, Min(0f)] private float _dropMarginMetres = 0.2f;

        public float HoverScale => IsCalm ? 1f : _hoverScale;
        public SpringTuning Scale => _scale;
        public float SwallowImpulse => IsCalm ? 0f : _swallowImpulse;
        public float DropMarginMetres => _dropMarginMetres;
    }
}
