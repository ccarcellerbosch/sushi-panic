using System;
using System.Collections.Generic;
using System.Linq;
using SushiPanic.Domain.Economy;
using SushiPanic.Domain.Save;
using SushiPanic.Domain.Services;

namespace SushiPanic.Domain.Floor
{
    public sealed class FloorService : IFloorService
    {
        private static readonly Type[] DependsOn = { typeof(IWalletService) };

        private readonly FurnitureDefinition[] _catalogue;
        private readonly FloorLayout _layout;
        private readonly FloorGrid _grid;
        private readonly PathFinder _pathFinder;
        private readonly int[] _owned;
        private readonly int[] _bought;
        private readonly TableLayout[] _tables;

        private IWalletService _wallet;
        private ITableOccupancy _occupancy;
        private int _nextId = 1;

        public FloorService(FloorPlan plan, IEnumerable<FurnitureDefinition> furniture)
        {
            Plan = plan ?? throw new ArgumentNullException(nameof(plan));
            _catalogue = furniture?.ToArray() ?? throw new ArgumentNullException(nameof(furniture));
            _layout = new FloorLayout(plan, _catalogue);
            _grid = new FloorGrid(plan.Columns, plan.Rows);
            _pathFinder = new PathFinder(_grid);
            _owned = new int[_catalogue.Length];
            _bought = new int[_catalogue.Length];

            _tables = new TableLayout[FloorLayout.CountTableSlots(plan, _catalogue)];

            foreach (FurniturePlacement placement in plan.StartingLayout)
            {
                if (_layout.Check(placement, FloorLayout.NoId) != PlacementCheck.Allowed)
                {
                    throw new ArgumentException("The starting furniture doesn't fit the floor; validate the catalogue first.", nameof(plan));
                }

                Add(placement);
            }

            _layout.WriteTo(_grid);
        }

        public IReadOnlyList<Type> Dependencies => DependsOn;

        public event Action<int> OnFurnitureBought;
        public event Action<PlacedFurniture> OnFurniturePlaced;
        public event Action<PlacedFurniture> OnFurnitureMoved;
        public event Action<PlacedFurniture> OnFurnitureStored;

        public FloorPlan Plan { get; }
        public IReadOnlyList<FurnitureDefinition> Furniture => _catalogue;
        public IReadOnlyList<PlacedFurniture> Placed => _layout.Placed;
        public int TableSlotCount => _tables.Length;

        public void Initialize() => _wallet = ServiceLocator.GetService<IWalletService>();

        public void WatchTables(ITableOccupancy occupancy) => _occupancy = occupancy;

        public bool TryGetTable(int tableSlot, out TableLayout table)
        {
            if (tableSlot < 0 || tableSlot >= _tables.Length)
            {
                throw new ArgumentOutOfRangeException(nameof(tableSlot), tableSlot, "No table slot has this index.");
            }

            table = _tables[tableSlot];
            return table != null;
        }

        public bool TryFindPlaced(int id, out PlacedFurniture placed) => _layout.TryFind(id, out placed);

        public int Owned(int furniture) => _owned[CheckFurniture(furniture)];

        public int Bought(int furniture) => _bought[CheckFurniture(furniture)];

        public ShopOutcome Buy(int furniture)
        {
            FurnitureDefinition definition = _layout.Definition(furniture);
            if (definition.MaxBought > 0 && _bought[furniture] >= definition.MaxBought)
            {
                return ShopOutcome.SoldOut;
            }

            if (!_wallet.TrySpend(definition.Price))
            {
                return ShopOutcome.NotEnoughCoins;
            }

            _bought[furniture]++;
            _owned[furniture]++;
            OnFurnitureBought?.Invoke(furniture);
            return ShopOutcome.Bought;
        }

        public PlacementCheck CheckPlace(FurniturePlacement placement)
        {
            RequireOwned(placement.Furniture);
            return _layout.Check(placement, FloorLayout.NoId);
        }

        public PlacementCheck Place(FurniturePlacement placement, out PlacedFurniture placed)
        {
            PlacementCheck check = CheckPlace(placement);
            if (check != PlacementCheck.Allowed)
            {
                placed = null;
                return check;
            }

            _owned[placement.Furniture]--;
            placed = Add(placement);
            _layout.WriteTo(_grid);
            OnFurniturePlaced?.Invoke(placed);
            return PlacementCheck.Allowed;
        }

        public PlacementCheck CheckMove(int id, FurniturePlacement placement)
        {
            PlacedFurniture placed = Find(id);
            if (placement.Furniture != placed.Placement.Furniture)
            {
                throw new ArgumentException("A move can't change which piece it is.", nameof(placement));
            }

            return IsInUse(placed) ? PlacementCheck.TableInUse : _layout.Check(placement, id);
        }

        public PlacementCheck Move(int id, FurniturePlacement placement)
        {
            PlacementCheck check = CheckMove(id, placement);
            if (check != PlacementCheck.Allowed)
            {
                return check;
            }

            PlacedFurniture placed = Find(id);
            placed.Placement = placement;
            UpdateTable(placed);
            _layout.WriteTo(_grid);
            OnFurnitureMoved?.Invoke(placed);
            return PlacementCheck.Allowed;
        }

        public PlacementCheck Store(int id)
        {
            PlacedFurniture placed = Find(id);
            if (IsInUse(placed))
            {
                return PlacementCheck.TableInUse;
            }

            if (placed.IsTable && _tables.Count(table => table != null) == 1)
            {
                return PlacementCheck.LastTable;
            }

            _layout.Remove(placed);
            if (placed.IsTable)
            {
                _tables[placed.TableSlot] = null;
            }

            _owned[placed.Placement.Furniture]++;
            _layout.WriteTo(_grid);
            OnFurnitureStored?.Invoke(placed);
            return PlacementCheck.Allowed;
        }

        public bool TryFindSpot(int furniture, FloorCell near, out FurniturePlacement placement)
        {
            FurnitureDefinition definition = _layout.Definition(furniture);
            placement = default;
            long best = long.MaxValue;
            for (int y = 0; y < Plan.Rows; y++)
            {
                for (int x = 0; x < Plan.Columns; x++)
                {
                    var candidate = new FurniturePlacement(furniture, new FloorCell(x, y), 0);
                    long distance = SquaredDistance(candidate.Footprint(definition), near);
                    if (distance < best && _layout.Check(candidate, FloorLayout.NoId) == PlacementCheck.Allowed)
                    {
                        best = distance;
                        placement = candidate;
                    }
                }
            }

            return best != long.MaxValue;
        }

        public bool TryFindPath(FloorCell from, FloorCell to, List<FloorCell> path) => _pathFinder.TryFindPath(from, to, path);

        public void WriteTo(SaveData save)
        {
            save.Furniture = new FurnitureSave
            {
                Owned = (int[])_owned.Clone(),
                Bought = (int[])_bought.Clone(),
                Placed = _layout.Placed.Select(placed => new PlacedFurnitureSave
                {
                    Furniture = placed.Placement.Furniture,
                    X = placed.Placement.Origin.X,
                    Y = placed.Placement.Origin.Y,
                    QuarterTurns = placed.Placement.QuarterTurns,
                    TableSlot = placed.TableSlot,
                }).ToArray(),
            };
        }

        // A save from before furniture existed keeps the starting layout. The version tells it, not a null: a JSON
        // reader may well fill in an empty FurnitureSave.
        public void ReadFrom(SaveData save)
        {
            if (save.Version < SaveData.FirstVersionWithFurniture)
            {
                return;
            }

            FurnitureSave saved = save.Furniture;
            SaveDataException.Require(saved != null, "The save has no furniture.");
            SaveDataException.Require(saved.Owned?.Length == _catalogue.Length && saved.Bought?.Length == _catalogue.Length && saved.Placed != null,
                "The save's furniture doesn't match the shop.");

            _layout.Clear();
            Array.Clear(_tables, 0, _tables.Length);
            foreach (PlacedFurnitureSave entry in saved.Placed)
            {
                SaveDataException.Require(entry != null && entry.Furniture >= 0 && entry.Furniture < _catalogue.Length &&
                                          entry.QuarterTurns >= 0 && entry.QuarterTurns < FurniturePlacement.QuarterTurnsPerTurn,
                    "The save has furniture that doesn't exist.");
                var placement = new FurniturePlacement(entry.Furniture, new FloorCell(entry.X, entry.Y), entry.QuarterTurns);
                SaveDataException.Require(_layout.Check(placement, FloorLayout.NoId) == PlacementCheck.Allowed,
                    "The save has furniture where it can't stand.");
                bool isTable = _catalogue[entry.Furniture].IsTable;
                SaveDataException.Require(!isTable || (entry.TableSlot >= 0 && entry.TableSlot < _tables.Length && _tables[entry.TableSlot] == null),
                    "The save has two tables in one slot.");
                Add(placement, isTable ? entry.TableSlot : PlacedFurniture.NoTable);
            }

            SaveDataException.Require(_tables.Any(table => table != null), "The save has no table.");
            for (int furniture = 0; furniture < _catalogue.Length; furniture++)
            {
                SaveDataException.Require(saved.Owned[furniture] >= 0 && saved.Bought[furniture] >= 0, "The save has a negative furniture count.");
            }

            Array.Copy(saved.Owned, _owned, _owned.Length);
            Array.Copy(saved.Bought, _bought, _bought.Length);
            _layout.WriteTo(_grid);
        }

        public void Dispose()
        {
            OnFurnitureBought = null;
            OnFurniturePlaced = null;
            OnFurnitureMoved = null;
            OnFurnitureStored = null;
        }

        // A new table takes the first free slot.
        private PlacedFurniture Add(FurniturePlacement placement)
        {
            if (!_catalogue[placement.Furniture].IsTable)
            {
                return Add(placement, PlacedFurniture.NoTable);
            }

            int slot = Array.IndexOf(_tables, null);
            if (slot < 0)
            {
                throw new InvalidOperationException("Every table slot is taken; the shop sold more tables than the floor holds.");
            }

            return Add(placement, slot);
        }

        private PlacedFurniture Add(FurniturePlacement placement, int tableSlot)
        {
            var placed = new PlacedFurniture(_nextId++, placement, tableSlot);
            _layout.Add(placed);
            UpdateTable(placed);
            return placed;
        }

        private void UpdateTable(PlacedFurniture placed)
        {
            if (!placed.IsTable)
            {
                return;
            }

            FurnitureDefinition definition = _catalogue[placed.Placement.Furniture];
            var seats = new FloorCell[definition.Seats.Count];
            for (int seat = 0; seat < seats.Length; seat++)
            {
                seats[seat] = placed.Placement.Seat(definition, seat);
            }

            _tables[placed.TableSlot] = new TableLayout(placed.Placement.Footprint(definition), seats);
        }

        // In half cells, so the middle of an even footprint stays a whole number.
        private static long SquaredDistance(FloorRect footprint, FloorCell cell)
        {
            long dx = 2L * footprint.X + footprint.Width - (2L * cell.X + 1);
            long dy = 2L * footprint.Y + footprint.Height - (2L * cell.Y + 1);
            return dx * dx + dy * dy;
        }

        private bool IsInUse(PlacedFurniture placed) => placed.IsTable && _occupancy != null && _occupancy.IsTableInUse(placed.TableSlot);

        private PlacedFurniture Find(int id)
        {
            if (!TryFindPlaced(id, out PlacedFurniture placed))
            {
                throw new ArgumentException("No placed furniture has the id " + id + ".", nameof(id));
            }

            return placed;
        }

        private void RequireOwned(int furniture)
        {
            if (Owned(furniture) == 0)
            {
                throw new InvalidOperationException("Only furniture in the inventory can be placed.");
            }
        }

        private int CheckFurniture(int furniture)
        {
            _layout.Definition(furniture);
            return furniture;
        }
    }
}
