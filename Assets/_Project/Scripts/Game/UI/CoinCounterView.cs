using SushiPanic.Domain.Economy;
using SushiPanic.Domain.Services;
using SushiPanic.Feel;
using SushiPanic.Game.Feedback;
using TMPro;
using UnityEngine;

namespace SushiPanic.Game.UI
{
    /// <summary>
    /// The coin counter of the HUD. The number rolls toward the balance and the counter punches when coins come in
    /// (spec §12, "Pay"); it flashes red when something can't be paid ("Not enough coins"). Sleeps (disables Update)
    /// once everything has settled.
    /// </summary>
    public sealed class CoinCounterView : MonoBehaviour
    {
        // Close enough to show the exact balance and stop rolling.
        private const float CaughtUp = 0.5f;

        [SerializeField] private TMP_Text _label;
        [Tooltip("Scaled by the punch; usually the counter's background.")]
        [SerializeField] private RectTransform _punchTarget;
        [SerializeField] private FeelConfig _feel;

        private readonly LazyService<IWalletService> _wallet = new LazyService<IWalletService>();

        private float _shown;
        private int _balance;
        private Spring _punch;
        private Tween _refusal;
        private Color _labelColor;

        private UiFeel Feel => _feel.Ui;

        private void Awake()
        {
            _balance = _wallet.Value.Coins;
            _shown = _balance;
            _labelColor = _label.color;
            _wallet.Value.OnCoinsChanged += HandleCoinsChanged;
            _wallet.Value.OnSpendRefused += HandleSpendRefused;
            Draw();
            enabled = false;
        }

        private void OnDestroy()
        {
            if (_wallet.IsResolved)
            {
                _wallet.Value.OnCoinsChanged -= HandleCoinsChanged;
                _wallet.Value.OnSpendRefused -= HandleSpendRefused;
            }
        }

        private void HandleCoinsChanged(int coins)
        {
            if (coins > _balance)
            {
                _punch.Impulse(Feel.CoinPunchImpulse);
            }

            _balance = coins;
            enabled = true;
        }

        private void HandleSpendRefused(int price)
        {
            _refusal = Tween.Start(Feel.NotEnoughCoinsSeconds);
            enabled = true;
        }

        private void Update()
        {
            float deltaTime = Time.unscaledDeltaTime;
            _shown = Damp.Toward(_shown, _balance, Feel.CoinRollSharpness, deltaTime);
            _punch.Step(0f, Feel.CoinPunch, deltaTime);
            _punchTarget.localScale = Vector3.one * (1f + _punch.Value);
            _label.color = Color.Lerp(Feel.NotEnoughCoinsColor, _labelColor, _refusal.Step(deltaTime));

            bool hasCaughtUp = Mathf.Abs(_balance - _shown) < CaughtUp;
            if (hasCaughtUp)
            {
                _shown = _balance;
            }

            Draw();
            if (hasCaughtUp && _punch.IsSettled(0f) && !_refusal.IsRunning)
            {
                _punch = default;
                _punchTarget.localScale = Vector3.one;
                enabled = false;
            }
        }

        private void Draw() => _label.SetText("{0}", Mathf.Round(_shown));
    }
}
