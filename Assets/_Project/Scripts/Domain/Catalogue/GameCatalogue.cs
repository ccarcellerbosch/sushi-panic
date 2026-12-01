using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using SushiPanic.Domain.Board;
using SushiPanic.Domain.Floor;
using SushiPanic.Domain.Orders;

namespace SushiPanic.Domain.Catalogue
{
    /// <summary>
    /// Every authored number the rules need: board size, chains, gates, stations, spawn table, upgrades, the floor
    /// and the orders.
    /// Built once at start-up from the settings assets; the services treat it as read-only.
    /// </summary>
    public sealed class GameCatalogue
    {
        /// <summary>Longest chain the economy formulas support without overflowing.</summary>
        public const int MaxChainLength = 20;

        private readonly ChainDefinition[] _chains;
        private readonly StationDefinition[] _stations;

        public GameCatalogue(
            int boardColumns,
            int boardRows,
            IEnumerable<ChainDefinition> chains,
            IEnumerable<StationDefinition> stations,
            SpawnTable spawnTable,
            UpgradeTable upgrades,
            FloorPlan floor,
            OrderTable orders)
        {
            BoardColumns = boardColumns;
            BoardRows = boardRows;
            _chains = chains?.ToArray() ?? throw new ArgumentNullException(nameof(chains));
            _stations = stations?.ToArray() ?? throw new ArgumentNullException(nameof(stations));
            SpawnTable = spawnTable ?? throw new ArgumentNullException(nameof(spawnTable));
            Upgrades = upgrades ?? throw new ArgumentNullException(nameof(upgrades));
            Floor = floor ?? throw new ArgumentNullException(nameof(floor));
            Orders = orders ?? throw new ArgumentNullException(nameof(orders));
        }

        public int BoardColumns { get; }
        public int BoardRows { get; }
        public IReadOnlyList<ChainDefinition> Chains => _chains;
        public IReadOnlyList<StationDefinition> Stations => _stations;
        public SpawnTable SpawnTable { get; }
        public UpgradeTable Upgrades { get; }
        public FloorPlan Floor { get; }
        public OrderTable Orders { get; }

        /// <summary>Checks the data against the rules of the spec. Returns one readable line per problem; empty means valid.</summary>
        public IReadOnlyList<string> Validate()
        {
            var problems = new List<string>();

            if (BoardColumns < 2 || BoardRows < 2)
            {
                problems.Add("The board needs at least 2 x 2 cells.");
            }

            ValidateChains(problems);
            ValidateStations(problems);
            SpawnTable.Validate(problems);
            Upgrades.Validate(problems);

            if (SpawnTable.QualityCount < Upgrades.MaxLevel)
            {
                problems.Add("The spawn table needs one row per quality upgrade level.");
            }

            Floor.Validate(problems);
            Orders.Validate(problems);
            ValidateOrdersAgainstChains(problems);

            // An order brings one customer per dish, and each needs a seat.
            for (int table = 0; table < Floor.Tables.Count; table++)
            {
                if (Floor.Tables[table].Seats.Count < Order.MaxDishes)
                {
                    problems.Add("Table " + table.ToString(CultureInfo.InvariantCulture) + " needs " +
                                 Order.MaxDishes.ToString(CultureInfo.InvariantCulture) + " seats, one per dish an order can hold.");
                }
            }

            return problems;
        }

        private void ValidateChains(ICollection<string> problems)
        {
            if (_chains.Length == 0)
            {
                problems.Add("There are no chains.");
            }

            foreach (ChainDefinition chain in _chains)
            {
                string name = "Chain '" + chain.Id + "'";
                if (string.IsNullOrWhiteSpace(chain.Id))
                {
                    problems.Add("A chain has no id.");
                }

                if (chain.LevelCount < 2 || chain.LevelCount > MaxChainLength)
                {
                    problems.Add(name + " must have between 2 and " + MaxChainLength.ToString(CultureInfo.InvariantCulture) + " levels.");
                }

                if (chain.LevelCount < SpawnTable.LevelCount)
                {
                    problems.Add(name + " is shorter than the levels the spawn table can produce.");
                }

                int previousGate = 1;
                foreach (GateDefinition gate in chain.Gates)
                {
                    // Level 1 always spawns, so the first possible gate is level 2.
                    if (gate.Level <= previousGate || gate.Level > chain.LevelCount)
                    {
                        problems.Add(name + " has a gate at level " + gate.Level.ToString(CultureInfo.InvariantCulture) +
                                     "; gates must be above level 1, inside the chain and in increasing order.");
                    }

                    if (gate.Cost <= 0)
                    {
                        problems.Add(name + " has a gate that costs nothing.");
                    }

                    if (string.IsNullOrWhiteSpace(gate.IngredientId))
                    {
                        problems.Add(name + " has a gate without an ingredient.");
                    }

                    previousGate = gate.Level;
                }
            }

            foreach (string duplicate in Duplicates(_chains.Select(chain => chain.Id)))
            {
                problems.Add("Two chains share the id '" + duplicate + "'.");
            }
        }

        private void ValidateStations(ICollection<string> problems)
        {
            if (_stations.Length == 0)
            {
                problems.Add("There are no stations.");
            }

            foreach (StationDefinition station in _stations)
            {
                string name = "Station '" + station.Id + "'";
                if (string.IsNullOrWhiteSpace(station.Id))
                {
                    problems.Add("A station has no id.");
                }

                if (station.Chain < 0 || station.Chain >= _chains.Length)
                {
                    problems.Add(name + " points to a chain that does not exist.");
                }

                if (station.UnlockCost < 0)
                {
                    problems.Add(name + " has a negative unlock cost.");
                }
            }

            foreach (string duplicate in Duplicates(_stations.Select(station => station.Id)))
            {
                problems.Add("Two stations share the id '" + duplicate + "'.");
            }
        }

        // Orders never ask for a level behind a gate the player hasn't bought, so the lowest order level and the
        // scripted first order must come before every chain's first gate.
        private void ValidateOrdersAgainstChains(ICollection<string> problems)
        {
            foreach (ChainDefinition chain in _chains)
            {
                if (chain.Gates.Count > 0 && chain.Gates[0].Level <= Orders.MinLevel)
                {
                    problems.Add("Chain '" + chain.Id + "' has its first gate at or below the lowest order level.");
                }
            }

            Item first = Orders.FirstOrder;
            if (first.Chain >= _chains.Length)
            {
                problems.Add("The first order points to a chain that does not exist.");
                return;
            }

            ChainDefinition firstChain = _chains[first.Chain];
            if (firstChain.Gates.Count > 0 && first.Level >= firstChain.Gates[0].Level)
            {
                problems.Add("The first order asks for a dish behind a gate.");
            }
        }

        private static IEnumerable<string> Duplicates(IEnumerable<string> ids) =>
            ids.GroupBy(id => id, StringComparer.Ordinal).Where(group => group.Count() > 1).Select(group => group.Key);
    }
}
