using System;
using SushiPanic.Feel;
using UnityEngine;

namespace SushiPanic.Game.Feedback
{
    /// <summary>How UI answers: a button that can't do what was asked shakes (spec §12, "Not enough coins").</summary>
    [Serializable]
    public sealed class UiFeel
    {
        [Tooltip("Amplitude in canvas pixels.")]
        [SerializeField] private ShakeTuning _buttonNo = new ShakeTuning(14f, 10f, 0.35f);

        public ShakeTuning ButtonNo => _buttonNo;
    }
}
