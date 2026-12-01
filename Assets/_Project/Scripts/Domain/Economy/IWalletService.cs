using System;
using SushiPanic.Domain.Save;
using SushiPanic.Domain.Services;

namespace SushiPanic.Domain.Economy
{
    /// <summary>The player's coins, the only currency in the game (spec §8).</summary>
    public interface IWalletService : IService, ISaveParticipant
    {
        int Coins { get; }

        /// <summary>Raised with the new balance after every change.</summary>
        event Action<int> OnCoinsChanged;

        /// <summary>A purchase failed for lack of coins, for the "not enough coins" feedback. Args: the price.</summary>
        event Action<int> OnSpendRefused;

        /// <summary>Adds a positive amount. The balance saturates instead of overflowing.</summary>
        void Add(int amount);

        /// <summary>Spends the amount if the balance covers it; otherwise leaves the balance untouched.</summary>
        bool TrySpend(int amount);
    }
}
