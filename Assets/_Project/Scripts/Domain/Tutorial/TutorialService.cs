using System;
using System.Collections.Generic;
using SushiPanic.Domain.Board;
using SushiPanic.Domain.Catalogue;
using SushiPanic.Domain.Economy;
using SushiPanic.Domain.Floor;
using SushiPanic.Domain.Orders;
using SushiPanic.Domain.Save;
using SushiPanic.Domain.Services;
using SushiPanic.Domain.Stations;

namespace SushiPanic.Domain.Tutorial
{
    public sealed class TutorialService : ITutorialService
    {
        private const int None = -1;

        private static readonly Type[] DependsOn =
        {
            typeof(IBoardService), typeof(IOrderService), typeof(IStationService), typeof(IFloorService), typeof(IWalletService),
        };

        private readonly HashSet<string> _chapters = new HashSet<string>(StringComparer.Ordinal);
        private readonly HashSet<string> _features = new HashSet<string>(StringComparer.Ordinal);

        private IBoardService _board;
        private IOrderService _orders;
        private IStationService _stations;
        private IFloorService _floor;
        private IWalletService _wallet;
        private bool _isSkipped;

        // Searching the board is cached until the board or the orders change.
        private bool _isPairStale = true;
        private int _pairFrom = None;
        private int _pairInto = None;
        private bool _isTableStale = true;
        private int _servableTable = None;

        public IReadOnlyList<Type> Dependencies => DependsOn;

        public void Initialize()
        {
            _board = ServiceLocator.GetService<IBoardService>();
            _orders = ServiceLocator.GetService<IOrderService>();
            _stations = ServiceLocator.GetService<IStationService>();
            _floor = ServiceLocator.GetService<IFloorService>();
            _wallet = ServiceLocator.GetService<IWalletService>();

            _board.OnItemSpawned += HandleItemSpawned;
            _board.OnItemMoved += HandleBoardChanged;
            _board.OnItemsMerged += HandleItemsMerged;
            _board.OnItemsSwapped += HandleBoardChanged;
            _board.OnItemSold += HandleItemSold;
            _board.OnSaleUndone += HandleSaleUndone;
            _board.OnItemServed += HandleItemServed;
            _orders.OnCustomerArrived += HandleCustomerArrived;
            _orders.OnOrderServed += HandleOrderServed;
            _orders.OnCustomerLeft += HandleCustomerLeft;
        }

        public bool IsChapterDone(string chapter) => _isSkipped || _chapters.Contains(chapter);

        public void MarkChapterDone(string chapter) => _chapters.Add(RequireId(chapter, nameof(chapter)));

        public bool IsRevealed(string feature) => _isSkipped || _features.Contains(feature);

        public void Reveal(string feature) => _features.Add(RequireId(feature, nameof(feature)));

        public bool TryGetMergePair(out int from, out int into)
        {
            if (_isPairStale)
            {
                FindMergePair();
                _isPairStale = false;
            }

            from = _pairFrom;
            into = _pairInto;
            return _pairFrom != None;
        }

        public bool TryGetServableTable(out int table)
        {
            if (_isTableStale)
            {
                _servableTable = None;
                for (int candidate = 0; candidate < _orders.TableCount && _servableTable == None; candidate++)
                {
                    if (_orders.CanServe(candidate))
                    {
                        _servableTable = candidate;
                    }
                }

                _isTableStale = false;
            }

            table = _servableTable;
            return _servableTable != None;
        }

        public bool TryGetAffordableUpgrade(int station, out UpgradeKind kind)
        {
            kind = default;
            if (!_stations.IsUnlocked(station))
            {
                return false;
            }

            int cheapest = int.MaxValue;
            UpgradeTable upgrades = _stations.Upgrades;
            for (int each = 0; each <= (int)UpgradeKind.Quality; each++)
            {
                int level = _stations.UpgradeLevel(station, (UpgradeKind)each);
                int cost = level < upgrades.MaxLevel ? upgrades.CostToReach((UpgradeKind)each, level + 1) : int.MaxValue;
                if (cost < cheapest)
                {
                    cheapest = cost;
                    kind = (UpgradeKind)each;
                }
            }

            return cheapest <= _wallet.Coins;
        }

        public bool TryGetAffordableDecoration(out int furniture)
        {
            furniture = None;
            int cheapest = int.MaxValue;
            for (int each = 0; each < _floor.Furniture.Count; each++)
            {
                FurnitureDefinition piece = _floor.Furniture[each];
                bool isForSale = piece.MaxBought <= 0 || _floor.Bought(each) < piece.MaxBought;
                if (!piece.IsTable && isForSale && piece.Price < cheapest)
                {
                    cheapest = piece.Price;
                    furniture = each;
                }
            }

            return furniture != None && cheapest <= _wallet.Coins;
        }

        public void WriteTo(SaveData save) => save.Tutorial = new TutorialSave
        {
            IsSkipped = _isSkipped,
            Chapters = Sorted(_chapters),
            Features = Sorted(_features),
        };

        // A game saved before the tutorial existed has been played already: it has nothing to learn.
        public void ReadFrom(SaveData save)
        {
            _chapters.Clear();
            _features.Clear();
            MarkBoardChanged();
            if (save.Version < SaveData.FirstVersionWithTutorial)
            {
                _isSkipped = true;
                return;
            }

            TutorialSave tutorial = save.Tutorial;
            SaveDataException.Require(tutorial?.Chapters != null && tutorial.Features != null, "The save has no tutorial progress.");
            foreach (string chapter in tutorial.Chapters)
            {
                SaveDataException.Require(!string.IsNullOrEmpty(chapter), "The save's tutorial progress names an empty chapter.");
                _chapters.Add(chapter);
            }

            foreach (string feature in tutorial.Features)
            {
                SaveDataException.Require(!string.IsNullOrEmpty(feature), "The save's tutorial progress names an empty feature.");
                _features.Add(feature);
            }

            _isSkipped = tutorial.IsSkipped;
        }

        public void Dispose()
        {
            if (_board == null)
            {
                return;
            }

            _board.OnItemSpawned -= HandleItemSpawned;
            _board.OnItemMoved -= HandleBoardChanged;
            _board.OnItemsMerged -= HandleItemsMerged;
            _board.OnItemsSwapped -= HandleBoardChanged;
            _board.OnItemSold -= HandleItemSold;
            _board.OnSaleUndone -= HandleSaleUndone;
            _board.OnItemServed -= HandleItemServed;
            _orders.OnCustomerArrived -= HandleCustomerArrived;
            _orders.OnOrderServed -= HandleOrderServed;
            _orders.OnCustomerLeft -= HandleCustomerLeft;
        }

        private void HandleItemSpawned(int cell, Item item, BoardPoint origin) => MarkBoardChanged();

        private void HandleItemsMerged(int from, int into, Item result) => MarkBoardChanged();

        private void HandleBoardChanged(int first, int second) => MarkBoardChanged();

        private void HandleItemSold(int cell, Item item, int coins) => MarkBoardChanged();

        private void HandleSaleUndone(int cell, Item item) => MarkBoardChanged();

        private void HandleItemServed(int cell, Item item, ServeDestination destination) => MarkBoardChanged();

        private void HandleCustomerArrived(int table, Order order) => _isTableStale = true;

        private void HandleOrderServed(int table, Order order, int coins) => _isTableStale = true;

        private void HandleCustomerLeft(int table) => _isTableStale = true;

        private void MarkBoardChanged()
        {
            _isPairStale = true;
            _isTableStale = true;
        }

        // Equal dishes first, as that is cheap; the board then says whether they really merge (a gate may stop it).
        private void FindMergePair()
        {
            _pairFrom = None;
            _pairInto = None;
            IReadOnlyMergeBoard board = _board.Board;
            for (int from = 0; from < board.CellCount; from++)
            {
                if (!board.TryGetItem(from, out Item item))
                {
                    continue;
                }

                for (int into = from + 1; into < board.CellCount; into++)
                {
                    if (board.TryGetItem(into, out Item other) && other == item &&
                        _board.PreviewDrop(from, DropTarget.OnCell(into)) == DropOutcome.Merged)
                    {
                        _pairFrom = from;
                        _pairInto = into;
                        return;
                    }
                }
            }
        }

        private static string RequireId(string id, string name) =>
            !string.IsNullOrEmpty(id) ? id : throw new ArgumentException("A tutorial id can't be empty.", name);

        private static string[] Sorted(HashSet<string> ids)
        {
            var sorted = new List<string>(ids);
            sorted.Sort(StringComparer.Ordinal);
            return sorted.ToArray();
        }
    }
}
