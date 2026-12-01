using System;
using System.Collections.Generic;
using SushiPanic.Domain.Board;
using SushiPanic.Domain.Catalogue;
using SushiPanic.Domain.Core;
using SushiPanic.Domain.Economy;
using SushiPanic.Domain.Gates;
using SushiPanic.Domain.Services;
using SushiPanic.Domain.Stations;

namespace SushiPanic.Domain.Orders
{
    public sealed class OrderService : IOrderService
    {
        private const int PercentTotal = 100;
        private const int MaxItemsPerOrder = 2;
        private const int NoCell = -1;

        private static readonly Type[] DependsOn =
            { typeof(IWalletService), typeof(IBoardService), typeof(IGateService), typeof(IStationService) };

        private readonly GameCatalogue _catalogue;
        private readonly OrderTable _rules;
        private readonly IClock _clock;
        private readonly IRandom _random;
        private readonly Order?[] _orders;
        private readonly DateTime[] _nextArrivalUtc;
        private readonly int[] _openChains;
        private readonly int[] _orderCells = new int[MaxItemsPerOrder];

        private IWalletService _wallet;
        private IBoardService _board;
        private IGateService _gates;
        private IStationService _stations;
        private int _completedOrders;
        private bool _isFirstOrderPending = true;

        public OrderService(GameCatalogue catalogue, IClock clock, IRandom random)
        {
            _catalogue = catalogue ?? throw new ArgumentNullException(nameof(catalogue));
            _clock = clock ?? throw new ArgumentNullException(nameof(clock));
            _random = random ?? throw new ArgumentNullException(nameof(random));
            _rules = catalogue.Orders;
            _openChains = new int[catalogue.Chains.Count];

            int tables = catalogue.Floor.Tables.Count;
            _orders = new Order?[tables];
            _nextArrivalUtc = new DateTime[tables];

            // Staggered, so the first customers don't all walk in together.
            DateTime now = clock.UtcNow;
            for (int table = 0; table < tables; table++)
            {
                _nextArrivalUtc[table] = now + TimeSpan.FromTicks(_rules.ArrivalDelay.Ticks * (table + 1));
            }
        }

        public IReadOnlyList<Type> Dependencies => DependsOn;

        public event Action<int, Order> OnCustomerArrived;
        public event Action<int, Order, int> OnOrderServed;
        public event Action<int> OnOrderSkipped;

        public int TableCount => _orders.Length;

        public void Initialize()
        {
            _wallet = ServiceLocator.GetService<IWalletService>();
            _board = ServiceLocator.GetService<IBoardService>();
            _gates = ServiceLocator.GetService<IGateService>();
            _stations = ServiceLocator.GetService<IStationService>();
        }

        public bool TryGetOrder(int table, out Order order)
        {
            CheckTable(table);
            Order? stored = _orders[table];
            order = stored.GetValueOrDefault();
            return stored.HasValue;
        }

        public bool CanServe(int table) => TryGetOrder(table, out Order order) && FindItems(order);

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

        public ServeOutcome Serve(int table)
        {
            if (!TryGetOrder(table, out Order order))
            {
                return ServeOutcome.NoCustomer;
            }

            if (!FindItems(order))
            {
                return ServeOutcome.MissingItems;
            }

            for (int index = 0; index < order.Count; index++)
            {
                _board.TakeForOrder(_orderCells[index], table);
            }

            _wallet.Add(order.Reward);
            _completedOrders++;
            FreeTable(table);
            OnOrderServed?.Invoke(table, order, order.Reward);
            return ServeOutcome.Served;
        }

        public bool Skip(int table)
        {
            if (!TryGetOrder(table, out _))
            {
                return false;
            }

            FreeTable(table);
            OnOrderSkipped?.Invoke(table);
            return true;
        }

        public void Tick()
        {
            DateTime now = _clock.UtcNow;
            for (int table = 0; table < _orders.Length; table++)
            {
                if (!_orders[table].HasValue && now >= _nextArrivalUtc[table])
                {
                    Order order = _isFirstOrderPending ? FirstOrder() : NewOrder();
                    _isFirstOrderPending = false;
                    _orders[table] = order;
                    OnCustomerArrived?.Invoke(table, order);
                }
            }
        }

        public void Dispose()
        {
            OnCustomerArrived = null;
            OnOrderServed = null;
            OnOrderSkipped = null;
        }

        private Order FirstOrder()
        {
            Item item = _rules.FirstOrder;
            return new Order(item, EconomyRules.OrderReward(item.Level));
        }

        private Order NewOrder()
        {
            Item first = RollItem();
            bool asksForTwo = _completedOrders >= _rules.OrdersBeforePairs && _random.NextInt(0, PercentTotal) < _rules.PairChancePercent;
            if (!asksForTwo)
            {
                return new Order(first, EconomyRules.OrderReward(first.Level));
            }

            Item second = RollItem();
            int rewards = EconomyRules.OrderReward(first.Level) + EconomyRules.OrderReward(second.Level);
            int reward = (int)Math.Round(rewards * _rules.PairRewardPercent / (double)PercentTotal, MidpointRounding.AwayFromZero);
            return new Order(first, second, reward);
        }

        // Around the best dish discovered so far, but never behind a gate the player hasn't bought (spec §7).
        private Item RollItem()
        {
            int chain = RollChain();
            int offset = _rules.LevelOffset(_random.NextInt(0, PercentTotal));
            int highest = _gates.HighestReachableLevel(chain);
            int lowest = Math.Min(_rules.MinLevel, highest);
            int level = Math.Max(lowest, Math.Min(highest, _board.BestDiscoveredLevel(chain) + offset));
            return new Item(chain, level);
        }

        // Customers only ask for what an open station can make.
        private int RollChain()
        {
            int count = 0;
            IReadOnlyList<StationDefinition> stations = _catalogue.Stations;
            for (int station = 0; station < stations.Count; station++)
            {
                int chain = stations[station].Chain;
                if (_stations.IsUnlocked(station) && Array.IndexOf(_openChains, chain, 0, count) < 0)
                {
                    _openChains[count++] = chain;
                }
            }

            if (count == 0)
            {
                throw new InvalidOperationException("No station is open, so no customer can order anything.");
            }

            return count == 1 ? _openChains[0] : _openChains[_random.NextInt(0, count)];
        }

        /// <summary>Finds a distinct cell for each item of the order, lowest cells first, into <see cref="_orderCells"/>.</summary>
        private bool FindItems(Order order)
        {
            IReadOnlyMergeBoard board = _board.Board;
            for (int index = 0; index < order.Count; index++)
            {
                _orderCells[index] = NoCell;
                for (int cell = 0; cell < board.CellCount; cell++)
                {
                    if (board.TryGetItem(cell, out Item item) && item == order[index] && (index == 0 || cell != _orderCells[0]))
                    {
                        _orderCells[index] = cell;
                        break;
                    }
                }

                if (_orderCells[index] == NoCell)
                {
                    return false;
                }
            }

            return true;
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
