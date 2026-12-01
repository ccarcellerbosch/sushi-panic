namespace SushiPanic.Domain.Board
{
    /// <summary>
    /// Where a served item goes: a table, and which dish of its order. The orders decide it; the board only passes it
    /// on to the views, so the dish flies to the right customer.
    /// </summary>
    public readonly struct ServeDestination
    {
        public ServeDestination(int table, int dish)
        {
            Table = table;
            Dish = dish;
        }

        public int Table { get; }

        /// <summary>Index of the dish in the order, which is also the seat of the customer who asked for it.</summary>
        public int Dish { get; }
    }
}
