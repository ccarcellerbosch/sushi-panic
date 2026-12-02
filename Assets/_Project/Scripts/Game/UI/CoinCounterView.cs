using SushiPanic.Domain.Economy;
using SushiPanic.Domain.Services;
using SushiPanic.Feel;
using SushiPanic.Game.Feedback;
using TMPro;
using UnityEngine;

namespace SushiPanic.Game.UI
{
    /// <summary>
    /// The coin counter of the HUD. The number rolls toward the balance, less the coins still flying in, and punches
    /// as each one lands (spec §12, "Pay"); it flashes red when something can't be paid ("Not enough coins"). Sleeps
    /// (disables Update) once everything has settled.
    /// </summary>
    public sealed class CoinCounterView : MonoBehaviour
    {
        // Close enough to show the exact balance and stop rolling.
        private const float CaughtUp = 0.5f;

        [SerializeField] private TMP_Text _label;
        [Tooltip("Scaled by the punch; usually the counter's background.")]
        [SerializeField] private RectTransform _punchTarget;
        [Tooltip("Where flying coins land.")]
        [SerializeField] private RectTransform _coinIcon;
        [SerializeField] private FeelConfig _feel;

        private readonly LazyService<IWalletService> _wallet = new LazyService<IWalletService>();

        private float _shown;
        private int _balance;
        private int _held;
        private Spring _punch;
        private Tween _refusal;
        private Color _labelColor;

        private UiFeel Feel => _feel.Ui;

        /// <summary>The coin icon, in screen pixels: the canvas is a screen-space overlay.</summary>
        public Vector3 CoinTarget => _coinIcon.position;

        /// <summary>Coins already in the wallet but still flying here: the counter leaves them out until they land.</summary>
        public void Hold(int coins) => _held += coins;

        public void Land(int coins)
        {
            _held = Mathf.Max(0, _held - coins);
            _punch.Impulse(Feel.CoinPunchImpulse);
            enabled = true;
        }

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

        // The wallet changes before the event that says why, so the punch waits for the coins to land.
        private void HandleCoinsChanged(int coins)
        {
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
            int target = _balance - _held;
            _shown = Damp.Toward(_shown, target, Feel.CoinRollSharpness, deltaTime);
            _punch.Step(0f, Feel.CoinPunch, deltaTime);
            _punchTarget.localScale = Vector3.one * (1f + _punch.Value);
            _label.color = Color.Lerp(Feel.NotEnoughCoinsColor, _labelColor, _refusal.Step(deltaTime));

            bool hasCaughtUp = Mathf.Abs(target - _shown) < CaughtUp;
            if (hasCaughtUp)
            {
                _shown = target;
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
