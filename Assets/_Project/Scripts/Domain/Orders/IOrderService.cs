using System;
using SushiPanic.Domain.Board;
using SushiPanic.Domain.Save;
using SushiPanic.Domain.Services;

namespace SushiPanic.Domain.Orders
{
    /// <summary>
    /// Customers and their orders (spec §7): one group per table, one customer per dish, a new group shortly after a
    /// table empties. Nobody but a VIP runs out of patience, and nothing is ever lost. Tables are identified by their
    /// order slot (<see cref="Floor.PlacedFurniture.TableSlot"/>); only a slot with a table on the floor gets customers.
    /// </summary>
    public interface IOrderService : IService, ISaveParticipant
    {
        /// <summary>Customers took a table and placed an order. Args: table, order.</summary>
        event Action<int, Order> OnCustomerArrived;

        /// <summary>The order was served and paid; the customers leave. Args: table, order, coins paid.</summary>
        event Action<int, Order, int> OnOrderServed;

        /// <summary>A VIP ran out of patience and left without paying. Args: table.</summary>
        event Action<int> OnCustomerLeft;

        /// <summary>Table slots, placed or not: see <see cref="Floor.IFloorService.TableSlotCount"/>.</summary>
        int TableCount { get; }

        bool TryGetOrder(int table, out Order order);

        /// <summary>True when the table has customers and the board holds every dish of their order.</summary>
        bool CanServe(int table);

        /// <summary>
        /// True when the board holds this dish of the table's order. Dishes claim board items in order, so an order of
        /// the same dish twice needs two of them.
        /// </summary>
        bool IsDishReady(int table, int dish);

        /// <summary>True when some customer is waiting for this item, for the badges on the board.</summary>
        bool IsWanted(Item item);

        /// <summary>Time a VIP at this table still waits. False when nobody sits there or they aren't a VIP.</summary>
        bool TryGetTimeLeft(int table, out TimeSpan timeLeft);

        /// <summary>Takes the order's dishes off the board (lowest cells first) and pays the reward.</summary>
        ServeOutcome Serve(int table);

        /// <summary>Seats the customers whose time has come and lets out-of-time VIPs go. Cheap enough for every frame.</summary>
        void Tick();
    }
}
