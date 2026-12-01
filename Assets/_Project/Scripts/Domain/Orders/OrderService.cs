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
        private const int NoCell = -1;

        private static readonly Type[] DependsOn =
            { typeof(IWalletService), typeof(IBoardService), typeof(IGateService), typeof(IStationService) };

        private readonly GameCatalogue _catalogue;
        private readonly OrderTable _rules;
        private readonly IClock _clock;
        private readonly IRandom _random;
        private readonly Order?[] _orders;
        private readonly DateTime[] _nextArrivalUtc;
        private readonly DateTime[] _vipLeavesUtc;
        private readonly int[] _openChains;
        private readonly int[] _dishCells = new int[Order.MaxDishes];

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
            _vipLeavesUtc = new DateTime[tables];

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
        public event Action<int> OnCustomerLeft;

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

                if (now >= _nextArrivalUtc[table])
                {
                    Order order = _isFirstOrderPending ? FirstOrder() : NewOrder();
                    _isFirstOrderPending = false;
                    _orders[table] = order;
                    _vipLeavesUtc[table] = now + order.Patience;
                    OnCustomerArrived?.Invoke(table, order);
                }
            }
        }

        public void Dispose()
        {
            OnCustomerArrived = null;
            OnOrderServed = null;
            OnCustomerLeft = null;
        }

        private Order FirstOrder()
        {
            Item dish = _rules.FirstOrder;
            return Order.Single(dish, EconomyRules.OrderReward(dish.Level));
        }

        // Each roll is drawn only once its rule applies, so the sequence of draws stays easy to script in tests.
        private Order NewOrder()
        {
            VipRules vip = _rules.Vip;
            if (_completedOrders >= vip.OrdersBefore && _random.NextInt(0, PercentTotal) < vip.ChancePercent)
            {
                Item wish = RollDish();
                return Order.Vip(wish, Percent(EconomyRules.OrderReward(wish.Level), vip.RewardPercent), vip.Patience);
            }

            Item first = RollDish();
            bool asksForTwo = _completedOrders >= _rules.OrdersBeforePairs && _random.NextInt(0, PercentTotal) < _rules.PairChancePercent;
            if (!asksForTwo)
            {
                return Order.Single(first, EconomyRules.OrderReward(first.Level));
            }

            Item second = RollDish();
            int rewards = EconomyRules.OrderReward(first.Level) + EconomyRules.OrderReward(second.Level);
            return Order.Pair(first, second, Percent(rewards, _rules.PairRewardPercent));
        }

        // Around the best dish discovered so far, but never behind a gate the player hasn't bought (spec §7).
        private Item RollDish()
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

        private static int Percent(int amount, int percent) =>
            (int)Math.Round(amount * percent / (double)PercentTotal, MidpointRounding.AwayFromZero);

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
