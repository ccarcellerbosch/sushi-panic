using SushiPanic.Domain.Board;
using SushiPanic.Domain.Catalogue;
using SushiPanic.Domain.Economy;
using SushiPanic.Domain.Gates;
using SushiPanic.Domain.Orders;
using SushiPanic.Domain.Save;
using SushiPanic.Domain.Services;
using SushiPanic.Domain.Stations;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace SushiPanic.Game.Save
{
    /// <summary>
    /// Saves the game (spec §13): a moment after the last change, so a burst of merges is one write, and at once when
    /// the app goes to the background, which is the last chance before Android may kill it. Writing allocates, so it
    /// waits for the player to pause rather than running while they drag.
    /// </summary>
    public sealed class AutosaveDriver : MonoBehaviour
    {
        [Tooltip("Quiet time after the last change before the game is written.")]
        [SerializeField, Min(0.1f)] private float _debounceSeconds = 1.5f;

        private readonly LazyService<ISaveService> _saves = new LazyService<ISaveService>();
        private readonly LazyService<IWalletService> _wallet = new LazyService<IWalletService>();
        private readonly LazyService<IBoardService> _board = new LazyService<IBoardService>();
        private readonly LazyService<IGateService> _gates = new LazyService<IGateService>();
        private readonly LazyService<IStationService> _stations = new LazyService<IStationService>();
        private readonly LazyService<IOrderService> _orders = new LazyService<IOrderService>();

        private SaveStore _store;
        private bool _isDirty;
        private bool _isStopped;
        private float _lastChangeTime;

        /// <summary>Called by the bootstrap, after the save was loaded.</summary>
        public void Initialize(SaveStore store) => _store = store;

        /// <summary>Development only: deletes the save and starts a new game.</summary>
        public void DeleteSaveAndRestart()
        {
            _isStopped = true;
            _store.Delete();
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }

        private void Awake()
        {
            _wallet.Value.OnCoinsChanged += HandleCoinsChanged;
            IBoardService board = _board.Value;
            board.OnItemSpawned += HandleItemSpawned;
            board.OnItemMoved += HandleTwoCells;
            board.OnItemsMerged += HandleItemsMerged;
            board.OnItemsSwapped += HandleTwoCells;
            board.OnItemSold += HandleItemSold;
            board.OnSaleUndone += HandleSaleUndone;
            board.OnItemServed += HandleItemServed;
            _gates.Value.OnGateBought += HandleGateBought;
            _stations.Value.OnStationUnlocked += HandleStationOrTableChanged;
            _stations.Value.OnStationUpgraded += HandleStationUpgraded;
            _orders.Value.OnCustomerArrived += HandleCustomerArrived;
            _orders.Value.OnCustomerLeft += HandleStationOrTableChanged;
        }

        private void OnDestroy()
        {
            if (_wallet.IsResolved)
            {
                _wallet.Value.OnCoinsChanged -= HandleCoinsChanged;
            }

            if (_board.IsResolved)
            {
                IBoardService board = _board.Value;
                board.OnItemSpawned -= HandleItemSpawned;
                board.OnItemMoved -= HandleTwoCells;
                board.OnItemsMerged -= HandleItemsMerged;
                board.OnItemsSwapped -= HandleTwoCells;
                board.OnItemSold -= HandleItemSold;
                board.OnSaleUndone -= HandleSaleUndone;
                board.OnItemServed -= HandleItemServed;
            }

            if (_gates.IsResolved)
            {
                _gates.Value.OnGateBought -= HandleGateBought;
            }

            if (_stations.IsResolved)
            {
                _stations.Value.OnStationUnlocked -= HandleStationOrTableChanged;
                _stations.Value.OnStationUpgraded -= HandleStationUpgraded;
            }

            if (_orders.IsResolved)
            {
                _orders.Value.OnCustomerArrived -= HandleCustomerArrived;
                _orders.Value.OnCustomerLeft -= HandleStationOrTableChanged;
            }
        }

        private void Update()
        {
            if (_isDirty && Time.unscaledTime - _lastChangeTime >= _debounceSeconds)
            {
                Save();
            }
        }

        private void OnApplicationPause(bool paused)
        {
            if (paused)
            {
                Save();
            }
        }

        private void OnApplicationQuit() => Save();

        private void Save()
        {
            if (_store == null || _isStopped)
            {
                return;
            }

            _store.Write(_saves.Value.Capture());
            _isDirty = false;
        }

        private void MarkDirty()
        {
            _isDirty = true;
            _lastChangeTime = Time.unscaledTime;
        }

        // Every change of state ends up here; what changed doesn't matter, only that something did.
        private void HandleCoinsChanged(int coins) => MarkDirty();

        private void HandleItemSpawned(int cell, Item item, BoardPoint origin) => MarkDirty();

        private void HandleTwoCells(int first, int second) => MarkDirty();

        private void HandleItemsMerged(int from, int into, Item result) => MarkDirty();

        private void HandleItemSold(int cell, Item item, int coins) => MarkDirty();

        private void HandleSaleUndone(int cell, Item item) => MarkDirty();

        private void HandleItemServed(int cell, Item item, ServeDestination destination) => MarkDirty();

        private void HandleGateBought(int chain, GateDefinition gate) => MarkDirty();

        private void HandleStationUpgraded(int station, UpgradeKind kind, int level) => MarkDirty();

        private void HandleCustomerArrived(int table, Order order) => MarkDirty();

        private void HandleStationOrTableChanged(int index) => MarkDirty();
    }
}
