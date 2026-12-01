using System;
using System.Collections.Generic;
using System.Globalization;
using SushiPanic.Domain.Catalogue;
using SushiPanic.Domain.Core;
using SushiPanic.Domain.Economy;
using SushiPanic.Domain.Gates;
using SushiPanic.Domain.Save;
using SushiPanic.Domain.Services;

namespace SushiPanic.Domain.Board
{
    public sealed class BoardService : IBoardService
    {
        /// <summary>How long a sale can be undone (spec §4). The undo toast lasts as long.</summary>
        public static readonly TimeSpan SellUndoWindow = TimeSpan.FromSeconds(3);

        private static readonly Type[] DependsOn = { typeof(IWalletService), typeof(IGateService) };

        private readonly GameCatalogue _catalogue;
        private readonly MergeBoard _board;
        private readonly IClock _clock;
        private readonly DiscoveryLog _discoveries;

        private IWalletService _wallet;
        private IGateService _gates;
        private Sale? _lastSale;

        public BoardService(GameCatalogue catalogue, MergeBoard board, IClock clock)
        {
            _catalogue = catalogue ?? throw new ArgumentNullException(nameof(catalogue));
            _board = board ?? throw new ArgumentNullException(nameof(board));
            _clock = clock ?? throw new ArgumentNullException(nameof(clock));
            _discoveries = new DiscoveryLog(catalogue.Chains);
        }

        public IReadOnlyList<Type> Dependencies => DependsOn;
        public IReadOnlyMergeBoard Board => _board;

        public event Action<int, Item, BoardPoint> OnItemSpawned;
        public event Action<int, int> OnItemMoved;
        public event Action<int, int, Item> OnItemsMerged;
        public event Action<int, int> OnItemsSwapped;
        public event Action<int, Item, int> OnItemSold;
        public event Action<int, Item> OnSaleUndone;
        public event Action<Item, int> OnDishDiscovered;
        public event Action<int, Item, ServeDestination> OnItemServed;

        public void Initialize()
        {
            _wallet = ServiceLocator.GetService<IWalletService>();
            _gates = ServiceLocator.GetService<IGateService>();
        }

        public int BestDiscoveredLevel(int chain) => _discoveries.BestLevel(chain);

        public bool IsDiscovered(Item item) => _discoveries.IsSeen(item);

        public bool TrySpawn(Item item, BoardPoint origin, out int cell)
        {
            if (!_board.TryFindClosestEmptyCell(origin, out cell))
            {
                return false;
            }

            _board.Place(cell, item);
            OnItemSpawned?.Invoke(cell, item, origin);
            Discover(item);
            return true;
        }

        public DropOutcome PreviewDrop(int fromCell, DropTarget target) => Decide(fromCell, ItemIn(fromCell), target);

        public DropOutcome Drop(int fromCell, DropTarget target)
        {
            Item dragged = ItemIn(fromCell);
            DropOutcome outcome = Decide(fromCell, dragged, target);

            switch (outcome)
            {
                case DropOutcome.Sold:
                    Sell(fromCell, dragged);
                    break;

                case DropOutcome.Moved:
                    _board.Move(fromCell, target.Cell);
                    OnItemMoved?.Invoke(fromCell, target.Cell);
                    break;

                case DropOutcome.Merged:
                    Merge(fromCell, target.Cell);
                    break;

                case DropOutcome.Swapped:
                    _board.Swap(fromCell, target.Cell);
                    OnItemsSwapped?.Invoke(fromCell, target.Cell);
                    break;
            }

            return outcome;
        }

        public GatePurchase BuyGateAndMerge(int fromCell, int intoCell)
        {
            Item dragged = ItemIn(fromCell);
            if (DecideMerge(dragged, ItemIn(intoCell)) != DropOutcome.GateLocked)
            {
                throw new InvalidOperationException("These two cells do not need a gate to merge; use Drop instead.");
            }

            GatePurchase purchase = _gates.Buy(dragged.Chain, dragged.Level + 1);
            if (purchase == GatePurchase.Bought)
            {
                Merge(fromCell, intoCell);
            }

            return purchase;
        }

        public bool TryUndoLastSale()
        {
            if (!_lastSale.HasValue)
            {
                return false;
            }

            Sale sale = _lastSale.Value;
            if (_clock.UtcNow - sale.SoldAtUtc > SellUndoWindow)
            {
                _lastSale = null;
                return false;
            }

            if (_board.TryGetItem(sale.Cell, out _) || !_wallet.TrySpend(sale.Coins))
            {
                return false;
            }

            _lastSale = null;
            _board.Place(sale.Cell, sale.Item);
            OnSaleUndone?.Invoke(sale.Cell, sale.Item);
            return true;
        }

        public void WriteTo(SaveData save)
        {
            var cells = new List<CellSave>(_board.CellCount - _board.EmptyCellCount);
            for (int cell = 0; cell < _board.CellCount; cell++)
            {
                if (_board.TryGetItem(cell, out Item item))
                {
                    cells.Add(new CellSave { Cell = cell, Chain = item.Chain, Level = item.Level });
                }
            }

            save.Cells = cells.ToArray();
            save.DiscoveredLevels = new int[_catalogue.Chains.Count];
            for (int chain = 0; chain < save.DiscoveredLevels.Length; chain++)
            {
                save.DiscoveredLevels[chain] = _discoveries.Mask(chain);
            }
        }

        public void ReadFrom(SaveData save)
        {
            if (_board.EmptyCellCount != _board.CellCount)
            {
                throw new InvalidOperationException("A save can only be loaded into an empty board.");
            }

            SaveDataException.Require(save.Cells != null, "The save has no board.");
            foreach (CellSave saved in save.Cells)
            {
                SaveDataException.Require(saved != null && saved.Cell >= 0 && saved.Cell < _board.CellCount, "The save has an item off the board.");
                SaveDataException.Require(IsInCatalogue(saved.Chain, saved.Level), "The save has a dish that doesn't exist.");
                SaveDataException.Require(!_board.TryGetItem(saved.Cell, out _), "The save has two items in one cell.");
                _board.Place(saved.Cell, new Item(saved.Chain, saved.Level));
            }

            int[] discovered = save.DiscoveredLevels;
            SaveDataException.Require(discovered != null && discovered.Length == _catalogue.Chains.Count, "The save's discoveries don't match the chains.");
            for (int chain = 0; chain < discovered.Length; chain++)
            {
                SaveDataException.Require(_discoveries.TrySetMask(chain, discovered[chain]), "The save has discovered a level that doesn't exist.");
            }
        }

        public Item TakeForOrder(int cell, ServeDestination destination)
        {
            Item item = ItemIn(cell);
            _board.Remove(cell);
            OnItemServed?.Invoke(cell, item, destination);
            return item;
        }

        public void Dispose()
        {
            OnItemSpawned = null;
            OnItemMoved = null;
            OnItemsMerged = null;
            OnItemsSwapped = null;
            OnItemSold = null;
            OnSaleUndone = null;
            OnDishDiscovered = null;
            OnItemServed = null;
        }

        private bool IsInCatalogue(int chain, int level) =>
            chain >= 0 && chain < _catalogue.Chains.Count && level >= 1 && level <= _catalogue.Chains[chain].LevelCount;

        private DropOutcome Decide(int fromCell, Item dragged, DropTarget target)
        {
            switch (target.Kind)
            {
                case DropTargetKind.SellBin:
                    return DropOutcome.Sold;

                case DropTargetKind.Cell when target.Cell != fromCell:
                    return _board.TryGetItem(target.Cell, out Item onTarget) ? DecideMerge(dragged, onTarget) : DropOutcome.Moved;

                default:
                    return DropOutcome.Returned;
            }
        }

        private DropOutcome DecideMerge(Item dragged, Item target)
        {
            ChainDefinition chain = _catalogue.Chains[dragged.Chain];
            return MergeRules.Decide(dragged, target, chain.LevelCount, _gates.HighestReachableLevel(dragged.Chain));
        }

        private void Merge(int fromCell, int intoCell)
        {
            Item result = _board.Remove(fromCell).NextLevel();
            _board.Remove(intoCell);
            _board.Place(intoCell, result);
            OnItemsMerged?.Invoke(fromCell, intoCell, result);
            Discover(result);
        }

        private void Sell(int cell, Item item)
        {
            int coins = EconomyRules.SellValue(item.Level);
            _board.Remove(cell);
            _wallet.Add(coins);
            _lastSale = new Sale(cell, item, coins, _clock.UtcNow);
            OnItemSold?.Invoke(cell, item, coins);
        }

        private void Discover(Item item)
        {
            if (!_discoveries.Record(item))
            {
                return;
            }

            int bonus = EconomyRules.NewDishBonus(item.Level);
            _wallet.Add(bonus);
            OnDishDiscovered?.Invoke(item, bonus);
        }

        private Item ItemIn(int cell)
        {
            if (!_board.TryGetItem(cell, out Item item))
            {
                throw new ArgumentException(
                    "Cell " + cell.ToString(CultureInfo.InvariantCulture) + " is empty; only items on the board can be dropped.", nameof(cell));
            }

            return item;
        }

        private readonly struct Sale
        {
            public Sale(int cell, Item item, int coins, DateTime soldAtUtc)
            {
                Cell = cell;
                Item = item;
                Coins = coins;
                SoldAtUtc = soldAtUtc;
            }

            public int Cell { get; }
            public Item Item { get; }
            public int Coins { get; }
            public DateTime SoldAtUtc { get; }
        }
    }
}
