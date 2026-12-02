using SushiPanic.Domain.Board;
using SushiPanic.Domain.Orders;
using SushiPanic.Domain.Services;
using SushiPanic.Feel;
using SushiPanic.Game.Dining;
using SushiPanic.Game.Feedback;
using UnityEngine;

namespace SushiPanic.Game.UI
{
    /// <summary>
    /// Spec §12, "Pay": earned coins burst out where they were earned, then fly to the HUD one after another. The
    /// counter holds the amount back and counts each coin in as it lands. Coins come from a served table, the sell bin
    /// and the new-dish banner. Pooled icons, no allocations; sleeps while no coin flies.
    /// </summary>
    public sealed class CoinFlightView : MonoBehaviour
    {
        // A few icons say "a little", more say "a lot"; the amount itself is split among them.
        private const int CoinsPerIcon = 3;
        private const int MinIcons = 3;
        private const int MaxIcons = 10;
        private const float PopScale = 1.15f;
        private const float LandScale = 0.75f;

        [Tooltip("Pooled coin icons on the overlay canvas, hidden until they fly.")]
        [SerializeField] private RectTransform[] _icons = System.Array.Empty<RectTransform>();
        [SerializeField] private CoinCounterView _counter;
        [SerializeField] private Camera _camera;
        [SerializeField] private DiningView _dining;
        [SerializeField] private Transform _sellBin;
        [Tooltip("The new-dish banner's bonus, where its coins come from.")]
        [SerializeField] private RectTransform _bannerBonus;
        [Tooltip("The bonus leaves once the banner has popped in.")]
        [SerializeField, Min(0f)] private float _bannerDelaySeconds = 0.45f;
        [SerializeField] private FeedbackDirector _feedback;
        [SerializeField] private FeelConfig _feel;

        private readonly LazyService<IOrderService> _orders = new LazyService<IOrderService>();
        private readonly LazyService<IBoardService> _board = new LazyService<IBoardService>();

        private Flight[] _flights;

        private struct Flight
        {
            public bool IsActive;
            public Vector3 Source;
            public Vector3 Burst;
            public float Bow;
            public float Age;
            public float Departure;
            public int Amount;
        }

        /// <summary>True from a launch until the last coin lands, the banner's delayed coins included.</summary>
        public bool IsFlying => enabled;

        private UiFeel Feel => _feel.Ui;

        private void Awake()
        {
            _flights = new Flight[_icons.Length];
            foreach (RectTransform icon in _icons)
            {
                icon.gameObject.SetActive(false);
            }

            _orders.Value.OnOrderServed += HandleOrderServed;
            _board.Value.OnItemSold += HandleItemSold;
            _board.Value.OnDishDiscovered += HandleDishDiscovered;
            enabled = false;
        }

        private void OnDestroy()
        {
            if (_orders.IsResolved)
            {
                _orders.Value.OnOrderServed -= HandleOrderServed;
            }

            if (_board.IsResolved)
            {
                _board.Value.OnItemSold -= HandleItemSold;
                _board.Value.OnDishDiscovered -= HandleDishDiscovered;
            }
        }

        private void HandleOrderServed(int table, Order order, int coins) =>
            Launch(_camera.WorldToScreenPoint(_dining.BubblePosition(table)), coins, 0f);

        private void HandleItemSold(int cell, Item item, int coins) =>
            Launch(_camera.WorldToScreenPoint(_sellBin.position), coins, 0f);

        private void HandleDishDiscovered(Item dish, int bonus) => Launch(_bannerBonus.position, bonus, _bannerDelaySeconds);

        private void Launch(Vector3 source, int coins, float delay)
        {
            int icons = Mathf.Min(Mathf.Clamp(coins / CoinsPerIcon, MinIcons, MaxIcons), coins, FreeIcons());
            if (icons <= 0 || Feel.CoinFlightSeconds <= 0f)
            {
                // No juice, or every icon is in the air: the counter simply rolls to the new balance.
                return;
            }

            _counter.Hold(coins);
            float burst = Screen.height * Feel.CoinBurstShare;
            float bow = Screen.height * Feel.CoinBowShare;
            int left = coins;
            for (int coin = 0; coin < icons; coin++)
            {
                int amount = coin == icons - 1 ? left : coins / icons;
                left -= amount;
                _flights[FreeIcon()] = new Flight
                {
                    IsActive = true,
                    Source = source,
                    Burst = source + (Vector3)(Random.insideUnitCircle.normalized * burst * Random.Range(0.5f, 1f)),
                    Bow = Random.Range(-1f, 1f) * bow,
                    Age = -delay,
                    Departure = Feel.CoinPopSeconds + coin * Feel.CoinStaggerSeconds,
                    Amount = amount,
                };
            }

            enabled = true;
        }

        private void Update()
        {
            float flightSeconds = Feel.CoinFlightSeconds;
            Vector3 target = _counter.CoinTarget;
            float deltaTime = Time.unscaledDeltaTime;
            bool isAnyFlying = false;
            for (int slot = 0; slot < _flights.Length; slot++)
            {
                if (!_flights[slot].IsActive)
                {
                    continue;
                }

                ref Flight flight = ref _flights[slot];
                flight.Age += deltaTime;

                // The juice went off mid-flight: every coin lands at once.
                float progress = flightSeconds > 0f ? (flight.Age - flight.Departure) / flightSeconds : 1f;
                if (progress >= 1f)
                {
                    Land(slot);
                    continue;
                }

                isAnyFlying = true;
                if (flight.Age >= 0f)
                {
                    Draw(_icons[slot], flight, progress, target);
                }
            }

            enabled = isAnyFlying;
        }

        // Pops out of the source, waits its turn, then swoops to the counter along a bowed curve.
        private void Draw(RectTransform icon, in Flight flight, float progress, Vector3 target)
        {
            icon.gameObject.SetActive(true);
            if (progress < 0f)
            {
                float pop = Ease.Evaluate(EaseKind.OutBack, Mathf.Clamp01(flight.Age / Feel.CoinPopSeconds));
                icon.position = Vector3.LerpUnclamped(flight.Source, flight.Burst, pop);
                icon.localScale = Vector3.one * (PopScale * Mathf.Clamp01(pop));
                return;
            }

            float eased = Ease.Evaluate(Feel.CoinFlightEase, progress);
            Vector3 middle = Vector3.Lerp(flight.Burst, target, 0.5f) + Vector3.right * flight.Bow;
            icon.position = Vector3.Lerp(Vector3.Lerp(flight.Burst, middle, eased), Vector3.Lerp(middle, target, eased), eased);
            icon.localScale = Vector3.one * Mathf.Lerp(PopScale, LandScale, eased);
        }

        private void Land(int slot)
        {
            _flights[slot].IsActive = false;
            _icons[slot].gameObject.SetActive(false);
            _counter.Land(_flights[slot].Amount);
            _feedback.OnCoinLanded();
        }

        private int FreeIcons()
        {
            int free = 0;
            foreach (Flight flight in _flights)
            {
                free += flight.IsActive ? 0 : 1;
            }

            return free;
        }

        private int FreeIcon()
        {
            for (int slot = 0; slot < _flights.Length; slot++)
            {
                if (!_flights[slot].IsActive)
                {
                    return slot;
                }
            }

            return -1;
        }
    }
}
