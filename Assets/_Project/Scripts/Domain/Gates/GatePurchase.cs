namespace SushiPanic.Domain.Gates
{
    public enum GatePurchase
    {
        Bought,
        AlreadyBought,

        /// <summary>Gates are bought in order; an earlier one is still missing.</summary>
        NotNextGate,

        NotEnoughCoins,
    }
}
