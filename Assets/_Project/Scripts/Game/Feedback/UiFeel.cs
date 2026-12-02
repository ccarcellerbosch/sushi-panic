using System;
using SushiPanic.Feel;
using UnityEngine;

namespace SushiPanic.Game.Feedback
{
    /// <summary>
    /// How UI answers (spec §12): a refused button shakes and the coin counter flashes, the counter rolls up with a
    /// punch, and the "New dish!" banner pops in.
    /// </summary>
    [Serializable]
    public sealed class UiFeel : FeelGroup
    {
        [Tooltip("Amplitude in canvas pixels.")]
        [SerializeField] private ShakeTuning _buttonNo = new ShakeTuning(14f, 10f, 0.35f);

        [Header("Coin counter")]
        [Tooltip("How fast the shown number rolls toward the real balance, per second.")]
        [SerializeField, Min(1f)] private float _coinRollSharpness = 8f;
        [SerializeField] private float _coinPunchImpulse = 4f;
        [SerializeField] private SpringTuning _coinPunch = new SpringTuning(6f, 0.35f);

        [Tooltip("How long the coin counter stays red after a purchase it can't pay.")]
        [SerializeField, Min(0.05f)] private float _notEnoughCoinsSeconds = 0.6f;
        [SerializeField] private Color _notEnoughCoinsColor = new Color32(214, 52, 40, 255);

        [Header("New dish banner")]
        [SerializeField, Min(0.1f)] private float _bannerSeconds = 2.2f;
        [SerializeField, Range(0.1f, 1f)] private float _bannerPopStartScale = 0.5f;
        [SerializeField] private SpringTuning _bannerPop = new SpringTuning(5f, 0.35f);

        public ShakeTuning ButtonNo => IsCalm ? Still : _buttonNo;
        public float NotEnoughCoinsSeconds => IsCalm ? 0f : _notEnoughCoinsSeconds;
        public Color NotEnoughCoinsColor => _notEnoughCoinsColor;
        public float BannerSeconds => _bannerSeconds;
        public float BannerPopStartScale => IsCalm ? 1f : _bannerPopStartScale;
        public SpringTuning BannerPop => IsCalm ? Settled : _bannerPop;
        public float CoinRollSharpness => IsCalm ? Instant : _coinRollSharpness;
        public float CoinPunchImpulse => IsCalm ? 0f : _coinPunchImpulse;
        public SpringTuning CoinPunch => _coinPunch;
    }
}
