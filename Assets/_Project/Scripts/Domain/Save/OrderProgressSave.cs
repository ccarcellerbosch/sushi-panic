using System;

namespace SushiPanic.Domain.Save
{
    /// <summary>The customers and how far the player has come with orders, in a save.</summary>
    [Serializable]
    public sealed class OrderProgressSave
    {
        public int CompletedOrders;
        public bool IsFirstOrderPending = true;
        public TableSave[] Tables = Array.Empty<TableSave>();
    }
}
