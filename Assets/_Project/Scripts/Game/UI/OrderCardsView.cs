using System;
using SushiPanic.Domain.Board;
using SushiPanic.Domain.Orders;
using SushiPanic.Domain.Services;
using SushiPanic.Game.Dishes;
using UnityEngine;

namespace SushiPanic.Game.UI
{
    /// <summary>
    /// The order cards, one per table (spec §7). They follow the customers, and their Serve buttons follow the board:
    /// whenever the dishes on the board change, each card asks the domain whether its order can be served.
    /// </summary>
    public sealed class OrderCardsView : MonoBehaviour
    {
        [Tooltip("One card per table, in table order.")]
        [SerializeField] private OrderCardView[] _cards = Array.Empty<OrderCardView>();
        [SerializeField] private DishCatalogue _dishes;

        private readonly LazyService<IOrderService> _orders = new LazyService<IOrderService>();
        private readonly LazyService<IBoardService> _board = new LazyService<IBoardService>();

        private void Awake()
        {
            IOrderService orders = _orders.Value;
            if (_cards.Length != orders.TableCount)
            {
                throw new InvalidOperationException(
                    $"{_cards.Length} order cards for {orders.TableCount} tables. Rebuild the scene: Sushi Panic/Scene/Rebuild Main Scene.");
            }

            Action<OrderCardView> serve = Serve;
            for (int table = 0; table < _cards.Length; table++)
            {
                _cards[table].Setup(table, serve);
                if (orders.TryGetOrder(table, out Order order))
                {
                    _cards[table].Show(order, _dishes);
                }
            }

            orders.OnCustomerArrived += HandleCustomerArrived;
            orders.OnOrderServed += HandleOrderServed;
            orders.OnOrderSkipped += HandleOrderSkipped;

            IBoardService board = _board.Value;
            board.OnItemSpawned += HandleItemSpawned;
            board.OnItemsMerged += HandleItemsMerged;
            board.OnItemSold += HandleItemSold;
            board.OnSaleUndone += HandleSaleUndone;
            RefreshServable();
        }

        private void OnDestroy()
        {
            if (_orders.IsResolved)
            {
                IOrderService orders = _orders.Value;
                orders.OnCustomerArrived -= HandleCustomerArrived;
                orders.OnOrderServed -= HandleOrderServed;
                orders.OnOrderSkipped -= HandleOrderSkipped;
            }

            if (_board.IsResolved)
            {
                IBoardService board = _board.Value;
                board.OnItemSpawned -= HandleItemSpawned;
                board.OnItemsMerged -= HandleItemsMerged;
                board.OnItemSold -= HandleItemSold;
                board.OnSaleUndone -= HandleSaleUndone;
            }
        }

        // The button only shows while the order can be served, so the outcome is always Served.
        private void Serve(OrderCardView card) => _orders.Value.Serve(card.Table);

        private void HandleCustomerArrived(int table, Order order)
        {
            _cards[table].Show(order, _dishes);
            RefreshServable();
        }

        // Serving takes dishes off the board, which may change what the other cards can serve.
        private void HandleOrderServed(int table, Order order, int coins)
        {
            _cards[table].Hide();
            RefreshServable();
        }

        private void HandleOrderSkipped(int table) => _cards[table].Hide();

        private void HandleItemSpawned(int cell, Item item, BoardPoint origin) => RefreshServable();

        private void HandleItemsMerged(int from, int into, Item result) => RefreshServable();

        private void HandleItemSold(int cell, Item item, int coins) => RefreshServable();

        private void HandleSaleUndone(int cell, Item item) => RefreshServable();

        private void RefreshServable()
        {
            IOrderService orders = _orders.Value;
            foreach (OrderCardView card in _cards)
            {
                card.SetServable(orders.CanServe(card.Table));
            }
        }
    }
}
