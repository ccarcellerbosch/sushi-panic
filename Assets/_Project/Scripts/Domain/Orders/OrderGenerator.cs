using System;
using System.Collections.Generic;
using SushiPanic.Domain.Board;
using SushiPanic.Domain.Catalogue;
using SushiPanic.Domain.Core;
using SushiPanic.Domain.Economy;
using SushiPanic.Domain.Gates;
using SushiPanic.Domain.Stations;

namespace SushiPanic.Domain.Orders
{
    /// <summary>
    /// Decides what new customers ask for (spec §7): which chain, which level, one dish or two, ordinary or VIP.
    /// Owned by <see cref="OrderService"/>, which gives it the services it reads.
    /// </summary>
    internal sealed class OrderGenerator
    {
        private const int PercentTotal = 100;

        private readonly GameCatalogue _catalogue;
        private readonly OrderTable _rules;
        private readonly IRandom _random;
        private readonly IBoardService _board;
        private readonly IGateService _gates;
        private readonly IStationService _stations;
        private readonly int[] _openChains;

        public OrderGenerator(GameCatalogue catalogue, IRandom random, IBoardService board, IGateService gates, IStationService stations)
        {
            _catalogue = catalogue;
            _rules = catalogue.Orders;
            _random = random;
            _board = board;
            _gates = gates;
            _stations = stations;
            _openChains = new int[catalogue.Chains.Count];
        }

        public Order FirstOrder()
        {
            Item dish = _rules.FirstOrder;
            return Order.Single(dish, EconomyRules.OrderReward(dish.Level));
        }

        // Each roll is drawn only once its rule applies, so the sequence of draws stays easy to script in tests.
        public Order NewOrder(int completedOrders)
        {
            VipRules vip = _rules.Vip;
            if (completedOrders >= vip.OrdersBefore && _random.NextInt(0, PercentTotal) < vip.ChancePercent)
            {
                Item wish = RollDish();
                return Order.Vip(wish, Percent(EconomyRules.OrderReward(wish.Level), vip.RewardPercent), vip.Patience);
            }

            Item first = RollDish();
            bool asksForTwo = completedOrders >= _rules.OrdersBeforePairs && _random.NextInt(0, PercentTotal) < _rules.PairChancePercent;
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
    }
}
