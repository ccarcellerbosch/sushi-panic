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
        private const int NoCell = -1;
        private const int StepCount = (int)TutorialStep.Done;
        private const int AllDone = (1 << StepCount) - 1;

        private static readonly Type[] DependsOn =
        {
            typeof(IBoardService), typeof(IOrderService), typeof(IStationService), typeof(IFloorService), typeof(IWalletService),
        };

        private IBoardService _board;
        private IOrderService _orders;
        private IStationService _stations;
        private IFloorService _floor;
        private IWalletService _wallet;

        // One bit per step, in TutorialStep order.
        private int _done;
        private int _cheapestDecoration = int.MaxValue;

        // Searching the board is cached until the board or the orders change.
        private bool _isPairStale = true;
        private int _pairFrom = NoCell;
        private int _pairInto = NoCell;
        private bool _isTableStale = true;
        private int _servableTable = NoCell;

        public IReadOnlyList<Type> Dependencies => DependsOn;

        public event Action<TutorialStep> OnStepChanged;

        public TutorialStep Current
        {
            get
            {
                for (int step = 0; step < StepCount; step++)
                {
                    if ((_done & (1 << step)) == 0)
                    {
                        return (TutorialStep)step;
                    }
                }

                return TutorialStep.Done;
            }
        }

        public bool IsReady
        {
            get
            {
                switch (Current)
                {
                    case TutorialStep.Cook:
                        return true;
                    case TutorialStep.Merge:
                        return TryGetMergePair(out _, out _);
                    case TutorialStep.Serve:
                        return TryGetServableTable(out _);
                    case TutorialStep.Upgrade:
                        return _wallet.Coins >= CheapestUpgrade();
                    case TutorialStep.Decorate:
                        return _wallet.Coins >= _cheapestDecoration;
                    default:
                        return false;
                }
            }
        }

        public void Initialize()
        {
            _board = ServiceLocator.GetService<IBoardService>();
            _orders = ServiceLocator.GetService<IOrderService>();
            _stations = ServiceLocator.GetService<IStationService>();
            _floor = ServiceLocator.GetService<IFloorService>();
            _wallet = ServiceLocator.GetService<IWalletService>();

            for (int furniture = 0; furniture < _floor.Furniture.Count; furniture++)
            {
                FurnitureDefinition piece = _floor.Furniture[furniture];
                if (!piece.IsTable)
                {
                    _cheapestDecoration = Math.Min(_cheapestDecoration, piece.Price);
                }
            }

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
            _stations.OnStationUpgraded += HandleStationUpgraded;
            _floor.OnFurniturePlaced += HandleFurniturePlaced;
        }

        public bool TryGetMergePair(out int from, out int into)
        {
            if (_isPairStale)
            {
                FindMergePair();
                _isPairStale = false;
            }

            from = _pairFrom;
            into = _pairInto;
            return _pairFrom != NoCell;
        }

        public bool TryGetServableTable(out int table)
        {
            if (_isTableStale)
            {
                _servableTable = NoCell;
                for (int candidate = 0; candidate < _orders.TableCount && _servableTable == NoCell; candidate++)
                {
                    if (_orders.CanServe(candidate))
                    {
                        _servableTable = candidate;
                    }
                }

                _isTableStale = false;
            }

            table = _servableTable;
            return _servableTable != NoCell;
        }

        public void WriteTo(SaveData save) => save.TutorialDone = _done;

        // A game saved before the tutorial existed has been played already: it has nothing to learn.
        public void ReadFrom(SaveData save)
        {
            if (save.Version < SaveData.FirstVersionWithTutorial)
            {
                _done = AllDone;
                return;
            }

            SaveDataException.Require(save.TutorialDone >= 0 && save.TutorialDone <= AllDone, "The save's tutorial progress isn't a known step.");
            _done = save.TutorialDone;
            MarkBoardChanged();
        }

        public void Dispose()
        {
            if (_board != null)
            {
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
                _stations.OnStationUpgraded -= HandleStationUpgraded;
                _floor.OnFurniturePlaced -= HandleFurniturePlaced;
            }

            OnStepChanged = null;
        }

        // Cooking is learnt once the board holds a pair to merge.
        private void HandleItemSpawned(int cell, Item item, BoardPoint origin)
        {
            MarkBoardChanged();
            if (TryGetMergePair(out _, out _))
            {
                Complete(TutorialStep.Cook);
            }
        }

        private void HandleItemsMerged(int from, int into, Item result)
        {
            MarkBoardChanged();
            Complete(TutorialStep.Cook);
            Complete(TutorialStep.Merge);
        }

        private void HandleBoardChanged(int first, int second) => MarkBoardChanged();

        private void HandleItemSold(int cell, Item item, int coins) => MarkBoardChanged();

        private void HandleSaleUndone(int cell, Item item) => MarkBoardChanged();

        private void HandleItemServed(int cell, Item item, ServeDestination destination) => MarkBoardChanged();

        private void HandleCustomerArrived(int table, Order order) => _isTableStale = true;

        private void HandleOrderServed(int table, Order order, int coins)
        {
            _isTableStale = true;
            Complete(TutorialStep.Serve);
        }

        private void HandleCustomerLeft(int table) => _isTableStale = true;

        private void HandleStationUpgraded(int station, UpgradeKind kind, int level) => Complete(TutorialStep.Upgrade);

        private void HandleFurniturePlaced(PlacedFurniture furniture)
        {
            if (!furniture.IsTable)
            {
                Complete(TutorialStep.Decorate);
            }
        }

        private void MarkBoardChanged()
        {
            _isPairStale = true;
            _isTableStale = true;
        }

        private void Complete(TutorialStep step)
        {
            TutorialStep before = Current;
            _done |= 1 << (int)step;
            if (Current != before)
            {
                OnStepChanged?.Invoke(Current);
            }
        }

        // Equal dishes first, as that is cheap; the board then says whether they really merge (a gate may stop it).
        private void FindMergePair()
        {
            _pairFrom = NoCell;
            _pairInto = NoCell;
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

        // The cheapest upgrade on any open station.
        private int CheapestUpgrade()
        {
            int cheapest = int.MaxValue;
            UpgradeTable upgrades = _stations.Upgrades;
            for (int station = 0; station < _stations.StationCount; station++)
            {
                if (!_stations.IsUnlocked(station))
                {
                    continue;
                }

                for (int kind = 0; kind <= (int)UpgradeKind.Quality; kind++)
                {
                    int level = _stations.UpgradeLevel(station, (UpgradeKind)kind);
                    if (level < upgrades.MaxLevel)
                    {
                        cheapest = Math.Min(cheapest, upgrades.CostToReach((UpgradeKind)kind, level + 1));
                    }
                }
            }

            return cheapest;
        }
    }
}
