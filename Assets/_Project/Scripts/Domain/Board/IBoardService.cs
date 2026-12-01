using System;
using SushiPanic.Domain.Gates;
using SushiPanic.Domain.Save;
using SushiPanic.Domain.Services;

namespace SushiPanic.Domain.Board
{
    /// <summary>Owns the merge board and applies the drop rules (spec §4). Views mirror it through these events.</summary>
    public interface IBoardService : IService, ISaveParticipant
    {
        IReadOnlyMergeBoard Board { get; }

        /// <summary>An item appeared in a cell, coming from a point such as a station output. Args: cell, item, origin.</summary>
        event Action<int, Item, BoardPoint> OnItemSpawned;

        /// <summary>Args: from cell, to cell.</summary>
        event Action<int, int> OnItemMoved;

        /// <summary>The item in the first cell merged into the second. Args: from cell, into cell, resulting item.</summary>
        event Action<int, int, Item> OnItemsMerged;

        /// <summary>Args: the two cells.</summary>
        event Action<int, int> OnItemsSwapped;

        /// <summary>Args: cell, item, coins paid.</summary>
        event Action<int, Item, int> OnItemSold;

        /// <summary>The last sale was undone and the item is back. Args: cell, item.</summary>
        event Action<int, Item> OnSaleUndone;

        /// <summary>A dish appeared for the first time and paid its bonus. Args: item, bonus coins.</summary>
        event Action<Item, int> OnDishDiscovered;

        /// <summary>An item left the board for a customer. Args: cell, item, where it goes.</summary>
        event Action<int, Item, ServeDestination> OnItemServed;

        /// <summary>The highest level of the chain that has appeared on the board, or 0 before the first.</summary>
        int BestDiscoveredLevel(int chain);

        /// <summary>True once this dish has appeared on the board, for the menu in the station panel.</summary>
        bool IsDiscovered(Item item);

        /// <summary>Places a new item in the empty cell closest to <paramref name="origin"/>. False when the board is full.</summary>
        bool TrySpawn(Item item, BoardPoint origin, out int cell);

        /// <summary>Applies the drop rules to the item in <paramref name="fromCell"/>.</summary>
        DropOutcome Drop(int fromCell, DropTarget target);

        /// <summary>What <see cref="Drop"/> would do, without doing it. Views use it to highlight targets while dragging.</summary>
        DropOutcome PreviewDrop(int fromCell, DropTarget target);

        /// <summary>
        /// Answers the gate prompt with "buy": buys the gate the merge of these two cells needs, then merges them.
        /// Nothing changes unless the result is <see cref="GatePurchase.Bought"/>.
        /// </summary>
        GatePurchase BuyGateAndMerge(int fromCell, int intoCell);

        /// <summary>
        /// Puts the last sold item back in its cell and takes the coins back. Fails once the undo window has passed,
        /// if the cell has been filled, or if the coins have been spent.
        /// </summary>
        bool TryUndoLastSale();

        /// <summary>Takes an item off the board for an order. The orders own the rule; this only moves the item.</summary>
        Item TakeForOrder(int cell, ServeDestination destination);
    }
}
