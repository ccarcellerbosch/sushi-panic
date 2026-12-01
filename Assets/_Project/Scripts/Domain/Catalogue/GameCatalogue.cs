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
    /// Every authored number the rules need: board size, chains, gates, stations, spawn table, upgrades, the floor,
    /// the furniture and the orders.
    /// Built once at start-up from the settings assets; the services treat it as read-only.
    /// </summary>
    public sealed class GameCatalogue
    {
        /// <summary>Longest chain the economy formulas support without overflowing.</summary>
        public const int MaxChainLength = 20;

        private readonly ChainDefinition[] _chains;
        private readonly StationDefinition[] _stations;
        private readonly FurnitureDefinition[] _furniture;

        public GameCatalogue(
            int boardColumns,
            int boardRows,
            IEnumerable<ChainDefinition> chains,
            IEnumerable<StationDefinition> stations,
            SpawnTable spawnTable,
            UpgradeTable upgrades,
            FloorPlan floor,
            IEnumerable<FurnitureDefinition> furniture,
            OrderTable orders)
        {
            BoardColumns = boardColumns;
            BoardRows = boardRows;
            _chains = chains?.ToArray() ?? throw new ArgumentNullException(nameof(chains));
            _stations = stations?.ToArray() ?? throw new ArgumentNullException(nameof(stations));
            SpawnTable = spawnTable ?? throw new ArgumentNullException(nameof(spawnTable));
            Upgrades = upgrades ?? throw new ArgumentNullException(nameof(upgrades));
            Floor = floor ?? throw new ArgumentNullException(nameof(floor));
            _furniture = furniture?.ToArray() ?? throw new ArgumentNullException(nameof(furniture));
            Orders = orders ?? throw new ArgumentNullException(nameof(orders));
        }

        public int BoardColumns { get; }
        public int BoardRows { get; }
        public IReadOnlyList<ChainDefinition> Chains => _chains;
        public IReadOnlyList<StationDefinition> Stations => _stations;
        public SpawnTable SpawnTable { get; }
        public UpgradeTable Upgrades { get; }
        public FloorPlan Floor { get; }
        public IReadOnlyList<FurnitureDefinition> Furniture => _furniture;

        /// <summary>Order slots: one per starting table and one per table the shop can sell. Needs a valid catalogue.</summary>
        public int TableSlotCount => FloorLayout.CountTableSlots(Floor, _furniture);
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

            int floorProblems = problems.Count;
            Floor.Validate(problems);
            bool isFurnitureValid = ValidateFurniture(problems);
            if (problems.Count == floorProblems && isFurnitureValid)
            {
                ValidateStartingLayout(problems);
            }

            Orders.Validate(problems);
            ValidateOrdersAgainstChains(problems);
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

        private bool ValidateFurniture(ICollection<string> problems)
        {
            int before = problems.Count;
            foreach (FurnitureDefinition piece in _furniture)
            {
                string name = "Furniture '" + piece.Id + "'";
                if (string.IsNullOrWhiteSpace(piece.Id) || piece.Width < 1 || piece.Height < 1 || piece.Price < 0 || piece.MaxBought < 0)
                {
                    problems.Add(name + " needs an id, a size of at least 1 x 1, and no negative price or limit.");
                }

                // An order brings one customer per dish, and each needs a seat. A table also opens an order slot, so
                // the shop must limit how many it sells.
                if (piece.IsTable && (piece.Seats.Count < Order.MaxDishes || piece.MaxBought == 0))
                {
                    problems.Add(name + " needs " + Order.MaxDishes.ToString(CultureInfo.InvariantCulture) +
                                 " seats and a limit on how many the shop sells.");
                }
            }

            foreach (string duplicate in Duplicates(_furniture.Select(piece => piece.Id)))
            {
                problems.Add("Two pieces of furniture share the id '" + duplicate + "'.");
            }

            return problems.Count == before;
        }

        // The starting furniture goes in one piece at a time, under the same rules as the player's.
        private void ValidateStartingLayout(ICollection<string> problems)
        {
            var layout = new FloorLayout(Floor, _furniture);
            bool hasTable = false;
            int id = FloorLayout.NoId;
            foreach (FurniturePlacement placement in Floor.StartingLayout)
            {
                if (placement.Furniture < 0 || placement.Furniture >= _furniture.Length)
                {
                    problems.Add("The starting furniture names a piece the shop doesn't have.");
                    return;
                }

                PlacementCheck check = layout.Check(placement, FloorLayout.NoId);
                if (check != PlacementCheck.Allowed)
                {
                    problems.Add($"The starting '{_furniture[placement.Furniture].Id}' at {placement.Origin} can't stand there: {check}.");
                    return;
                }

                bool isTable = _furniture[placement.Furniture].IsTable;
                hasTable |= isTable;
                layout.Add(new PlacedFurniture(++id, placement, isTable ? 0 : PlacedFurniture.NoTable));
            }

            if (!hasTable)
            {
                problems.Add("The floor starts without a table, so no customer could come.");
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
