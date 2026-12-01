namespace SushiPanic.Domain.Orders
{
    public enum ServeOutcome
    {
        Served = 0,

        /// <summary>Nobody sits at the table.</summary>
        NoCustomer = 1,

        /// <summary>The board doesn't hold every item of the order.</summary>
        MissingItems = 2,
    }
}
