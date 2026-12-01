using System;
using SushiPanic.Feel;
using UnityEngine;

namespace SushiPanic.Game.Feedback
{
    /// <summary>How UI answers: a refused button shakes, and the coin counter rolls up with a punch (spec §12).</summary>
    [Serializable]
    public sealed class UiFeel
    {
        [Tooltip("Amplitude in canvas pixels.")]
        [SerializeField] private ShakeTuning _buttonNo = new ShakeTuning(14f, 10f, 0.35f);

        [Header("Coin counter")]
        [Tooltip("How fast the shown number rolls toward the real balance, per second.")]
        [SerializeField, Min(1f)] private float _coinRollSharpness = 8f;
        [SerializeField] private float _coinPunchImpulse = 4f;
        [SerializeField] private SpringTuning _coinPunch = new SpringTuning(6f, 0.35f);

        public ShakeTuning ButtonNo => _buttonNo;
        public float CoinRollSharpness => _coinRollSharpness;
        public float CoinPunchImpulse => _coinPunchImpulse;
        public SpringTuning CoinPunch => _coinPunch;
    }
}
