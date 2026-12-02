using System;
using System.Collections.Generic;
using System.Linq;
using SushiPanic.Domain.Board;
using SushiPanic.Domain.Catalogue;
using SushiPanic.Domain.Core;
using SushiPanic.Domain.Economy;
using SushiPanic.Domain.Gates;
using SushiPanic.Domain.Save;
using SushiPanic.Domain.Services;

namespace SushiPanic.Domain.Stations
{
    public sealed class StationService : IStationService
    {
        private const int BaseLevel = 1;

        private static readonly UpgradeKind[] UpgradeKinds = (UpgradeKind[])Enum.GetValues(typeof(UpgradeKind));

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

        public int StationCount => _states.Length;

        public UpgradeTable Upgrades => _catalogue.Upgrades;

        public StationDefinition Definition(int station)
        {
            State(station);
            return _catalogue.Stations[station];
        }

        public bool IsUnlocked(int station) => State(station).Unlocked;

        public int Charges(int station) => State(station).Charges;

        public int Capacity(int station) => CapacityOf(State(station));

        public float RechargeProgress(int station)
        {
            StationState state = State(station);
            if (!state.Unlocked || state.Charges >= CapacityOf(state))
            {
                return 0f;
            }

            long period = _catalogue.Upgrades.ChargeTime(state.Level(UpgradeKind.Speed)).Ticks;
            long elapsed = (_clock.UtcNow - state.RechargeStartUtc).Ticks;
            return elapsed <= 0 ? 0f : Math.Min(1f, (float)elapsed / period);
        }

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

        public void WriteTo(SaveData save)
        {
            save.Stations = new StationSave[_states.Length];
            for (int station = 0; station < _states.Length; station++)
            {
                StationState state = _states[station];
                var levels = new int[UpgradeKinds.Length];
                for (int kind = 0; kind < levels.Length; kind++)
                {
                    levels[kind] = state.Level(UpgradeKinds[kind]);
                }

                save.Stations[station] = new StationSave
                {
                    Unlocked = state.Unlocked,
                    Charges = state.Charges,
                    RechargeStartUtcTicks = state.RechargeStartUtc.Ticks,
                    UpgradeLevels = levels,
                };
            }
        }

        // Charges earned while the app was closed are added on the next tick, from the saved recharge start.
        public void ReadFrom(SaveData save)
        {
            StationSave[] saved = save.Stations;
            SaveDataException.Require(saved != null && saved.Length == _states.Length, "The save's stations don't match the rules.");
            for (int station = 0; station < saved.Length; station++)
            {
                StationSave entry = saved[station];
                SaveDataException.Require(entry?.UpgradeLevels != null && entry.UpgradeLevels.Length == UpgradeKinds.Length,
                    "The save has a station without its upgrade levels.");
                SaveDataException.Require(Array.TrueForAll(entry.UpgradeLevels, level => level >= BaseLevel && level <= _catalogue.Upgrades.MaxLevel),
                    "The save has an upgrade level that doesn't exist.");
                SaveDataException.Require(entry.RechargeStartUtcTicks >= DateTime.MinValue.Ticks && entry.RechargeStartUtcTicks <= DateTime.MaxValue.Ticks,
                    "The save has a recharge time that isn't a date.");

                StationState state = _states[station];
                for (int kind = 0; kind < UpgradeKinds.Length; kind++)
                {
                    state.SetLevel(UpgradeKinds[kind], entry.UpgradeLevels[kind]);
                }

                SaveDataException.Require(entry.Charges >= 0 && entry.Charges <= CapacityOf(state) && (entry.Unlocked || entry.Charges == 0),
                    "The save has more charges than the station holds.");
                state.Unlocked = entry.Unlocked;
                state.Charges = entry.Charges;
                state.RechargeStartUtc = new DateTime(entry.RechargeStartUtcTicks, DateTimeKind.Utc);
            }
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
