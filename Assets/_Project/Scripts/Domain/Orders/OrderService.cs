using System;
using System.Collections.Generic;
using SushiPanic.Domain.Board;
using SushiPanic.Domain.Catalogue;
using SushiPanic.Domain.Core;
using SushiPanic.Domain.Economy;
using SushiPanic.Domain.Floor;
using SushiPanic.Domain.Gates;
using SushiPanic.Domain.Save;
using SushiPanic.Domain.Services;
using SushiPanic.Domain.Stations;

namespace SushiPanic.Domain.Orders
{
    public sealed class OrderService : IOrderService, ITableOccupancy
    {
        private const int NoCell = -1;

        private static readonly Type[] DependsOn =
            { typeof(IWalletService), typeof(IBoardService), typeof(IGateService), typeof(IStationService), typeof(IFloorService) };

        private readonly GameCatalogue _catalogue;
        private readonly OrderTable _rules;
        private readonly IClock _clock;
        private readonly IRandom _random;
        private readonly Order?[] _orders;
        private readonly DateTime[] _nextArrivalUtc;
        private readonly DateTime[] _vipLeavesUtc;
        private readonly int[] _dishCells = new int[Order.MaxDishes];

        private IWalletService _wallet;
        private IBoardService _board;
        private IFloorService _floor;
        private OrderGenerator _generator;
        private int _completedOrders;
        private bool _isFirstOrderPending = true;

        public OrderService(GameCatalogue catalogue, IClock clock, IRandom random)
        {
            _catalogue = catalogue ?? throw new ArgumentNullException(nameof(catalogue));
            _clock = clock ?? throw new ArgumentNullException(nameof(clock));
            _random = random ?? throw new ArgumentNullException(nameof(random));
            _rules = catalogue.Orders;

            int tables = catalogue.TableSlotCount;
            _orders = new Order?[tables];
            _nextArrivalUtc = new DateTime[tables];
            _vipLeavesUtc = new DateTime[tables];

            // Staggered, so the first customers don't all walk in together. A slot without a table waits for one.
            DateTime now = clock.UtcNow;
            for (int table = 0; table < tables; table++)
            {
                _nextArrivalUtc[table] = now + TimeSpan.FromTicks(_rules.ArrivalDelay.Ticks * (table + 1));
            }
        }

        public IReadOnlyList<Type> Dependencies => DependsOn;

        public event Action<int, Order> OnCustomerArrived;
        public event Action<int, Order, int> OnOrderServed;
        public event Action<int> OnCustomerLeft;

        public int TableCount => _orders.Length;

        public void Initialize()
        {
            _wallet = ServiceLocator.GetService<IWalletService>();
            _board = ServiceLocator.GetService<IBoardService>();
            _generator = new OrderGenerator(_catalogue, _random, _board,
                ServiceLocator.GetService<IGateService>(), ServiceLocator.GetService<IStationService>());
            _floor = ServiceLocator.GetService<IFloorService>();
            _floor.WatchTables(this);
            _floor.OnFurniturePlaced += HandleFurniturePlaced;
        }

        public bool IsTableInUse(int tableSlot)
        {
            CheckTable(tableSlot);
            return _orders[tableSlot].HasValue;
        }

        public bool TryGetOrder(int table, out Order order)
        {
            CheckTable(table);
            Order? stored = _orders[table];
            order = stored.GetValueOrDefault();
            return stored.HasValue;
        }

        public bool CanServe(int table) => TryGetOrder(table, out Order order) && FindDishes(order);

        public bool IsDishReady(int table, int dish)
        {
            if (!TryGetOrder(table, out Order order))
            {
                return false;
            }

            if (dish < 0 || dish >= order.Count)
            {
                throw new ArgumentOutOfRangeException(nameof(dish), dish, "The order has no such dish.");
            }

            FindDishes(order);
            return _dishCells[dish] != NoCell;
        }

        public bool IsWanted(Item item)
        {
            for (int table = 0; table < _orders.Length; table++)
            {
                if (_orders[table].HasValue && _orders[table].Value.Contains(item))
                {
                    return true;
                }
            }

            return false;
        }

        public bool TryGetTimeLeft(int table, out TimeSpan timeLeft)
        {
            if (!TryGetOrder(table, out Order order) || !order.IsVip)
            {
                timeLeft = TimeSpan.Zero;
                return false;
            }

            TimeSpan left = _vipLeavesUtc[table] - _clock.UtcNow;
            timeLeft = left > TimeSpan.Zero ? left : TimeSpan.Zero;
            return true;
        }

        public ServeOutcome Serve(int table)
        {
            if (!TryGetOrder(table, out Order order))
            {
                return ServeOutcome.NoCustomer;
            }

            if (!FindDishes(order))
            {
                return ServeOutcome.MissingItems;
            }

            for (int dish = 0; dish < order.Count; dish++)
            {
                _board.TakeForOrder(_dishCells[dish], new ServeDestination(table, dish));
            }

            _wallet.Add(order.Reward);
            _completedOrders++;
            FreeTable(table);
            OnOrderServed?.Invoke(table, order, order.Reward);
            return ServeOutcome.Served;
        }

        public void Tick()
        {
            DateTime now = _clock.UtcNow;
            for (int table = 0; table < _orders.Length; table++)
            {
                Order? seated = _orders[table];
                if (seated.HasValue)
                {
                    if (seated.Value.IsVip && now >= _vipLeavesUtc[table])
                    {
                        FreeTable(table);
                        OnCustomerLeft?.Invoke(table);
                    }

                    continue;
                }

                if (now >= _nextArrivalUtc[table] && _floor.TryGetTable(table, out _))
                {
                    Order order = _isFirstOrderPending ? _generator.FirstOrder() : _generator.NewOrder(_completedOrders);
                    _isFirstOrderPending = false;
                    _orders[table] = order;
                    _vipLeavesUtc[table] = now + order.Patience;
                    OnCustomerArrived?.Invoke(table, order);
                }
            }
        }

        public void WriteTo(SaveData save)
        {
            var tables = new TableSave[_orders.Length];
            for (int table = 0; table < tables.Length; table++)
            {
                var entry = new TableSave
                {
                    NextArrivalUtcTicks = _nextArrivalUtc[table].Ticks,
                    VipLeavesUtcTicks = _vipLeavesUtc[table].Ticks,
                };

                if (_orders[table].HasValue)
                {
                    Order order = _orders[table].Value;
                    entry.HasOrder = true;
                    entry.Reward = order.Reward;
                    entry.PatienceTicks = order.Patience.Ticks;
                    entry.DishChains = new int[order.Count];
                    entry.DishLevels = new int[order.Count];
                    for (int dish = 0; dish < order.Count; dish++)
                    {
                        entry.DishChains[dish] = order[dish].Chain;
                        entry.DishLevels[dish] = order[dish].Level;
                    }
                }

                tables[table] = entry;
            }

            save.Orders = new OrderProgressSave
            {
                CompletedOrders = _completedOrders,
                IsFirstOrderPending = _isFirstOrderPending,
                Tables = tables,
            };
        }

        // A VIP whose patience ran out while the app was closed leaves on the next tick. A save from before the shop
        // sold tables has fewer table slots; the new ones keep their fresh state.
        public void ReadFrom(SaveData save)
        {
            OrderProgressSave progress = save.Orders;
            SaveDataException.Require(progress?.Tables != null && progress.Tables.Length <= _orders.Length,
                "The save's tables don't match the floor.");
            SaveDataException.Require(progress.CompletedOrders >= 0, "The save has a negative order count.");

            for (int table = 0; table < progress.Tables.Length; table++)
            {
                TableSave entry = progress.Tables[table];
                SaveDataException.Require(entry != null, "The save has a table without its state.");
                SaveDataException.Require(!entry.HasOrder || _floor.TryGetTable(table, out _), "The save has customers at a table that isn't there.");
                _orders[table] = entry.HasOrder ? ReadOrder(entry) : (Order?)null;
                _nextArrivalUtc[table] = ReadTime(entry.NextArrivalUtcTicks);
                _vipLeavesUtc[table] = ReadTime(entry.VipLeavesUtcTicks);
            }

            _completedOrders = progress.CompletedOrders;
            _isFirstOrderPending = progress.IsFirstOrderPending;
        }

        public void Dispose()
        {
            if (_floor != null)
            {
                _floor.OnFurniturePlaced -= HandleFurniturePlaced;
            }

            OnCustomerArrived = null;
            OnOrderServed = null;
            OnCustomerLeft = null;
        }

        /// <summary>
        /// Gives each dish of the order its own board cell, lowest cells first, into <see cref="_dishCells"/>
        /// (<see cref="NoCell"/> when missing). True when every dish found one.
        /// </summary>
        private bool FindDishes(Order order)
        {
            IReadOnlyMergeBoard board = _board.Board;
            bool foundAll = true;
            for (int dish = 0; dish < order.Count; dish++)
            {
                _dishCells[dish] = NoCell;
                for (int cell = 0; cell < board.CellCount; cell++)
                {
                    if (board.TryGetItem(cell, out Item item) && item == order[dish] && !IsClaimed(cell, dish))
                    {
                        _dishCells[dish] = cell;
                        break;
                    }
                }

                foundAll &= _dishCells[dish] != NoCell;
            }

            return foundAll;
        }

        private bool IsClaimed(int cell, int byDishesBefore)
        {
            for (int dish = 0; dish < byDishesBefore; dish++)
            {
                if (_dishCells[dish] == cell)
                {
                    return true;
                }
            }

            return false;
        }

        private Order ReadOrder(TableSave entry)
        {
            int count = entry.DishChains?.Length ?? 0;
            SaveDataException.Require(count >= 1 && count <= Order.MaxDishes && entry.DishLevels?.Length == count,
                "The save has an order with a wrong number of dishes.");
            SaveDataException.Require(entry.Reward >= 0 && entry.PatienceTicks >= 0, "The save has an order with a negative reward or patience.");

            var dishes = new Item[count];
            for (int dish = 0; dish < count; dish++)
            {
                int chain = entry.DishChains[dish];
                int level = entry.DishLevels[dish];
                SaveDataException.Require(chain >= 0 && chain < _catalogue.Chains.Count && level >= 1 && level <= _catalogue.Chains[chain].LevelCount,
                    "The save has an order for a dish that doesn't exist.");
                dishes[dish] = new Item(chain, level);
            }

            if (count == 2)
            {
                return Order.Pair(dishes[0], dishes[1], entry.Reward);
            }

            return entry.PatienceTicks > 0
                ? Order.Vip(dishes[0], entry.Reward, TimeSpan.FromTicks(entry.PatienceTicks))
                : Order.Single(dishes[0], entry.Reward);
        }

        private static DateTime ReadTime(long ticks)
        {
            SaveDataException.Require(ticks >= DateTime.MinValue.Ticks && ticks <= DateTime.MaxValue.Ticks, "The save has a time that isn't a date.");
            return new DateTime(ticks, DateTimeKind.Utc);
        }

        // A new table gets its first customers after the usual wait.
        private void HandleFurniturePlaced(PlacedFurniture furniture)
        {
            if (furniture.IsTable)
            {
                _nextArrivalUtc[furniture.TableSlot] = _clock.UtcNow + _rules.ArrivalDelay;
            }
        }

        private void FreeTable(int table)
        {
            _orders[table] = null;
            _nextArrivalUtc[table] = _clock.UtcNow + _rules.ArrivalDelay;
        }

        private void CheckTable(int table)
        {
            if (table < 0 || table >= _orders.Length)
            {
                throw new ArgumentOutOfRangeException(nameof(table), table, "No table has this index.");
            }
        }
    }
}
