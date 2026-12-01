namespace SushiPanic.Domain.Floor
{
    public enum ShopOutcome
    {
        Bought = 0,
        NotEnoughCoins = 1,

        /// <summary>The shop sells no more of it.</summary>
        SoldOut = 2,
    }
}
