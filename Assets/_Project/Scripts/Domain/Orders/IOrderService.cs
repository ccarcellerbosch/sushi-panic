using System;
using SushiPanic.Domain.Board;
using SushiPanic.Domain.Services;

namespace SushiPanic.Domain.Orders
{
    /// <summary>
    /// Customers and their orders (spec §7): one customer per table, a new one shortly after a table empties, no
    /// patience timer and no failure. Tables are identified by their index in the floor plan.
    /// </summary>
    public interface IOrderService : IService
    {
        /// <summary>A customer took a table and placed an order. Args: table, order.</summary>
        event Action<int, Order> OnCustomerArrived;

        /// <summary>The order was served and paid; the customer leaves. Args: table, order, coins paid.</summary>
        event Action<int, Order, int> OnOrderServed;

        /// <summary>The player skipped the order; the customer leaves without paying. Args: table.</summary>
        event Action<int> OnOrderSkipped;

        int TableCount { get; }

        bool TryGetOrder(int table, out Order order);

        /// <summary>True when the table has a customer and the board holds every item of their order.</summary>
        bool CanServe(int table);

        /// <summary>True when some customer is waiting for this item, for the badges on the board.</summary>
        bool IsWanted(Item item);

        /// <summary>Takes the order's items off the board (lowest cells first) and pays the reward.</summary>
        ServeOutcome Serve(int table);

        /// <summary>Sends the customer away with no penalty. False when nobody sits at the table.</summary>
        bool Skip(int table);

        /// <summary>Seats the customers whose time has come. Cheap enough to call every frame.</summary>
        void Tick();
    }
}
