using SushiPanic.Domain.Board;
using SushiPanic.Domain.Catalogue;
using SushiPanic.Domain.Economy;
using SushiPanic.Domain.Floor;
using SushiPanic.Domain.Gates;
using SushiPanic.Domain.Orders;
using SushiPanic.Domain.Services;
using SushiPanic.Domain.Stations;
using SushiPanic.Game.Board;
using SushiPanic.Game.Platform;
using UnityEngine;

namespace SushiPanic.Game.Feedback
{
    /// <summary>
    /// The sound and vibration columns of the feedback matrix (spec §12). It listens to the domain events, and the
    /// board view tells it about picks, hovers and refused drops, so the rules never know about feedback. The juice
    /// toggle switches it off for the before/after video.
    /// </summary>
    public sealed class FeedbackDirector : MonoBehaviour, IItemFeedback
    {
        [SerializeField] private SoundPlayer _sounds;
        [SerializeField] private VfxPlayer _vfx;
        [Tooltip("Its motion goes calm with the juice off.")]
        [SerializeField] private FeelConfig _feel;
        [Tooltip("Merges this close together count as a combo, and each one sounds a step higher.")]
        [SerializeField, Min(0.1f)] private float _comboWindowSeconds = 1.2f;
        [SerializeField, Min(0)] private int _maxComboSteps = 7;
        [Tooltip("Semitones per combo step.")]
        [SerializeField, Min(0f)] private float _comboStepSemitones = 1f;

        private readonly LazyService<IBoardService> _board = new LazyService<IBoardService>();
        private readonly LazyService<IStationService> _stations = new LazyService<IStationService>();
        private readonly LazyService<IOrderService> _orders = new LazyService<IOrderService>();
        private readonly LazyService<IWalletService> _wallet = new LazyService<IWalletService>();
        private readonly LazyService<IGateService> _gates = new LazyService<IGateService>();
        private readonly LazyService<IFloorService> _floor = new LazyService<IFloorService>();

        private IHaptics _haptics;
        private MergeCombo _combo;
        private int _coins;
        private bool _isJuiceOn = true;

        public bool IsJuiceOn
        {
            get => _isJuiceOn;
            set
            {
                _isJuiceOn = value;
                _sounds.IsMuted = !value;
                _vfx.IsMuted = !value;
                _feel.IsJuiceOn = value;
            }
        }

        public void OnItemPicked() => Play(SoundCue.Tick, HapticCue.Selection);

        public void OnMergeHovered(Vector3 cell)
        {
            _vfx.Play(VfxCue.Ring, cell);
            Vibrate(HapticCue.Selection);
        }

        public void OnItemReturned() => Play(SoundCue.Thud);

        public void OnGateLocked() => Play(SoundCue.LockClick, HapticCue.Warning);

        private void Awake()
        {
            _haptics = Haptics.Create();

            // The asset outlives a play session in the editor: every session starts with the juice on.
            IsJuiceOn = true;
            _combo = new MergeCombo(_comboWindowSeconds, _maxComboSteps, _comboStepSemitones);
            _coins = _wallet.Value.Coins;

            IBoardService board = _board.Value;
            board.OnItemSpawned += HandleItemSpawned;
            board.OnItemsMerged += HandleItemsMerged;
            board.OnDishDiscovered += HandleDishDiscovered;
            IStationService stations = _stations.Value;
            stations.OnTapRejected += HandleTapRejected;
            stations.OnStationUpgraded += HandleStationUpgraded;
            stations.OnStationUnlocked += HandleStationUnlocked;
            _orders.Value.OnOrderServed += HandleOrderServed;
            _wallet.Value.OnCoinsChanged += HandleCoinsChanged;
            _wallet.Value.OnSpendRefused += HandleSpendRefused;
            _gates.Value.OnGateBought += HandleGateBought;
            _floor.Value.OnFurniturePlaced += HandleFurnitureLanded;
            _floor.Value.OnFurnitureMoved += HandleFurnitureLanded;
        }

        private void OnDestroy()
        {
            if (_board.IsResolved)
            {
                IBoardService board = _board.Value;
                board.OnItemSpawned -= HandleItemSpawned;
                board.OnItemsMerged -= HandleItemsMerged;
                board.OnDishDiscovered -= HandleDishDiscovered;
            }

            if (_stations.IsResolved)
            {
                IStationService stations = _stations.Value;
                stations.OnTapRejected -= HandleTapRejected;
                stations.OnStationUpgraded -= HandleStationUpgraded;
                stations.OnStationUnlocked -= HandleStationUnlocked;
            }

            if (_orders.IsResolved)
            {
                _orders.Value.OnOrderServed -= HandleOrderServed;
            }

            if (_wallet.IsResolved)
            {
                _wallet.Value.OnCoinsChanged -= HandleCoinsChanged;
                _wallet.Value.OnSpendRefused -= HandleSpendRefused;
            }

            if (_gates.IsResolved)
            {
                _gates.Value.OnGateBought -= HandleGateBought;
            }

            if (_floor.IsResolved)
            {
                _floor.Value.OnFurniturePlaced -= HandleFurnitureLanded;
                _floor.Value.OnFurnitureMoved -= HandleFurnitureLanded;
            }
        }

        private void HandleItemSpawned(int cell, Item item, BoardPoint origin) => Play(SoundCue.Pop, HapticCue.Light);

        private void HandleItemsMerged(int from, int into, Item result) =>
            Play(SoundCue.Merge, HapticCue.Medium, _combo.Next(Time.unscaledTime));

        private void HandleDishDiscovered(Item dish, int bonus) => Play(SoundCue.Fanfare, HapticCue.Success);

        private void HandleTapRejected(int station, TapOutcome outcome) => Play(SoundCue.Nope, HapticCue.Warning);

        private void HandleStationUpgraded(int station, UpgradeKind kind, int level) => Play(SoundCue.PowerUp, HapticCue.Medium);

        private void HandleStationUnlocked(int station) => Play(SoundCue.PowerUp, HapticCue.Success);

        private void HandleOrderServed(int table, Order order, int coins) => Play(SoundCue.Chime, HapticCue.Light);

        // Earning ticks; spending is already heard on what was bought.
        private void HandleCoinsChanged(int coins)
        {
            if (coins > _coins)
            {
                Play(SoundCue.CoinTick, HapticCue.Light);
            }

            _coins = coins;
        }

        private void HandleSpendRefused(int price) => Play(SoundCue.Buzz, HapticCue.Warning);

        private void HandleGateBought(int chain, GateDefinition gate) => Play(SoundCue.Fanfare, HapticCue.Success);

        private void HandleFurnitureLanded(PlacedFurniture furniture) => Play(SoundCue.Thump, HapticCue.Light);

        private void Play(SoundCue sound, HapticCue haptic, float pitch = 1f)
        {
            _sounds.Play(sound, pitch);
            Vibrate(haptic);
        }

        private void Play(SoundCue sound) => _sounds.Play(sound);

        private void Vibrate(HapticCue haptic)
        {
            if (_isJuiceOn)
            {
                _haptics.Play(haptic);
            }
        }
    }
}
