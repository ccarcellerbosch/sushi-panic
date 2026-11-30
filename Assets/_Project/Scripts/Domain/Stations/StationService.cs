using System;
using System.Collections.Generic;
using System.Linq;
using SushiPanic.Domain.Board;
using SushiPanic.Domain.Catalogue;
using SushiPanic.Domain.Core;
using SushiPanic.Domain.Economy;
using SushiPanic.Domain.Gates;
using SushiPanic.Domain.Services;

namespace SushiPanic.Domain.Stations
{
    public sealed class StationService : IStationService
    {
        private const int BaseLevel = 1;

        private static readonly Type[] DependsOn = { typeof(IWalletService), typeof(IGateService), typeof(IBoardService) };

        private readonly GameCatalogue _catalogue;
        private readonly IClock _clock;
        private readonly IRandom _random;
        private readonly StationState[] _states;

        private IWalletService _wallet;
        private IGateService _gates;
        private IBoardService _board;

        public StationService(GameCatalogue catalogue, IClock clock, IRandom random)
        {
            _catalogue = catalogue ?? throw new ArgumentNullException(nameof(catalogue));
            _clock = clock ?? throw new ArgumentNullException(nameof(clock));
            _random = random ?? throw new ArgumentNullException(nameof(random));

            DateTime now = clock.UtcNow;
            int startingCharges = catalogue.Upgrades.Capacity(BaseLevel);
            _states = catalogue.Stations
                .Select(station => station.UnlockCost == 0
                    ? new StationState(true, startingCharges, now)
                    : new StationState(false, 0, now))
                .ToArray();
        }

        public IReadOnlyList<Type> Dependencies => DependsOn;

        public event Action<int, int> OnChargesChanged;
        public event Action<int> OnStationUnlocked;
        public event Action<int, UpgradeKind, int> OnStationUpgraded;
        public event Action<int, TapOutcome> OnTapRejected;

        public void Initialize()
        {
            _wallet = ServiceLocator.GetService<IWalletService>();
            _gates = ServiceLocator.GetService<IGateService>();
            _board = ServiceLocator.GetService<IBoardService>();
        }

        public bool IsUnlocked(int station) => State(station).Unlocked;

        public int Charges(int station) => State(station).Charges;

        public int Capacity(int station) => CapacityOf(State(station));

        public int UpgradeLevel(int station, UpgradeKind kind) => State(station).Level(kind);

        public TapOutcome Tap(int station)
        {
            StationState state = State(station);
            if (!state.Unlocked)
            {
                return Reject(station, TapOutcome.Locked);
            }

            RefreshAndNotify(station, _clock.UtcNow);
            if (state.Charges == 0)
            {
                return Reject(station, TapOutcome.NoCharges);
            }

            if (_board.Board.EmptyCellCount == 0)
            {
                return Reject(station, TapOutcome.BoardFull);
            }

            state.Charges--;
            OnChargesChanged?.Invoke(station, state.Charges);

            StationDefinition definition = _catalogue.Stations[station];
            SpawnRolledItem(definition, state);
            if (RollsBonusItem(state))
            {
                // The bonus is free; with no room left it is simply skipped.
                SpawnRolledItem(definition, state);
            }

            return TapOutcome.Spawned;
        }

        public void Tick()
        {
            DateTime now = _clock.UtcNow;
            for (int station = 0; station < _states.Length; station++)
            {
                RefreshAndNotify(station, now);
            }
        }

        public UnlockOutcome Unlock(int station)
        {
            StationState state = State(station);
            if (state.Unlocked)
            {
                return UnlockOutcome.AlreadyUnlocked;
            }

            if (!_wallet.TrySpend(_catalogue.Stations[station].UnlockCost))
            {
                return UnlockOutcome.NotEnoughCoins;
            }

            state.Unlocked = true;
            state.Charges = CapacityOf(state);
            state.RechargeStartUtc = _clock.UtcNow;
            OnStationUnlocked?.Invoke(station);
            OnChargesChanged?.Invoke(station, state.Charges);
            return UnlockOutcome.Unlocked;
        }

        public UpgradeOutcome Upgrade(int station, UpgradeKind kind)
        {
            StationState state = State(station);
            if (!state.Unlocked)
            {
                return UpgradeOutcome.Locked;
            }

            int level = state.Level(kind);
            if (level >= _catalogue.Upgrades.MaxLevel)
            {
                return UpgradeOutcome.MaxLevel;
            }

            if (!_wallet.TrySpend(_catalogue.Upgrades.CostToReach(kind, level + 1)))
            {
                return UpgradeOutcome.NotEnoughCoins;
            }

            // Settle the time earned at the old speed and capacity before they change.
            RefreshAndNotify(station, _clock.UtcNow);
            state.SetLevel(kind, level + 1);
            OnStationUpgraded?.Invoke(station, kind, level + 1);
            return UpgradeOutcome.Upgraded;
        }

        public void Dispose()
        {
            OnChargesChanged = null;
            OnStationUnlocked = null;
            OnStationUpgraded = null;
            OnTapRejected = null;
        }

        private void SpawnRolledItem(StationDefinition definition, StationState state)
        {
            int level = _catalogue.SpawnTable.Roll(
                state.Level(UpgradeKind.Quality), _gates.HighestReachableLevel(definition.Chain), _random);
            _board.TrySpawn(new Item(definition.Chain, level), definition.Output, out _);
        }

        private bool RollsBonusItem(StationState state)
        {
            int chance = _catalogue.Upgrades.BonusChancePercent(state.Level(UpgradeKind.Quantity));
            return chance > 0 && _random.NextInt(0, 100) < chance;
        }

        private void RefreshAndNotify(int station, DateTime now)
        {
            if (Refresh(_states[station], now))
            {
                OnChargesChanged?.Invoke(station, _states[station].Charges);
            }
        }

        /// <summary>Adds the charges earned since the recharge started. Works the same for one frame or a week offline.</summary>
        private bool Refresh(StationState state, DateTime now)
        {
            if (!state.Unlocked)
            {
                return false;
            }

            int capacity = CapacityOf(state);
            if (state.Charges >= capacity)
            {
                // A full station banks no time: the next charge starts counting when a charge is used.
                state.RechargeStartUtc = now;
                return false;
            }

            long elapsed = (now - state.RechargeStartUtc).Ticks;
            if (elapsed < 0)
            {
                // The device clock went back. Restart the current charge instead of granting or taking any.
                state.RechargeStartUtc = now;
                return false;
            }

            long period = _catalogue.Upgrades.ChargeTime(state.Level(UpgradeKind.Speed)).Ticks;
            long earned = elapsed / period;
            if (earned == 0)
            {
                return false;
            }

            if (earned >= capacity - state.Charges)
            {
                state.Charges = capacity;
                state.RechargeStartUtc = now;
            }
            else
            {
                state.Charges += (int)earned;
                state.RechargeStartUtc = state.RechargeStartUtc.AddTicks(earned * period);
            }

            return true;
        }

        private TapOutcome Reject(int station, TapOutcome reason)
        {
            OnTapRejected?.Invoke(station, reason);
            return reason;
        }

        private int CapacityOf(StationState state) => _catalogue.Upgrades.Capacity(state.Level(UpgradeKind.Capacity));

        private StationState State(int station)
        {
            if (station < 0 || station >= _states.Length)
            {
                throw new ArgumentOutOfRangeException(nameof(station), station, "No station has this index.");
            }

            return _states[station];
        }

        private sealed class StationState
        {
            private readonly int[] _levels = { BaseLevel, BaseLevel, BaseLevel, BaseLevel };

            public StationState(bool unlocked, int charges, DateTime rechargeStartUtc)
            {
                Unlocked = unlocked;
                Charges = charges;
                RechargeStartUtc = rechargeStartUtc;
            }

            public bool Unlocked { get; set; }
            public int Charges { get; set; }

            /// <summary>When the charge currently recharging started counting.</summary>
            public DateTime RechargeStartUtc { get; set; }

            public int Level(UpgradeKind kind) => _levels[(int)kind];

            public void SetLevel(UpgradeKind kind, int level) => _levels[(int)kind] = level;
        }
    }
}
