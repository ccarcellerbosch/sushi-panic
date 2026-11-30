using System;
using System.Collections.Generic;

namespace SushiPanic.Domain.Economy
{
    public sealed class WalletService : IWalletService
    {
        public IReadOnlyList<Type> Dependencies => Array.Empty<Type>();

        public int Coins { get; private set; }

        public event Action<int> OnCoinsChanged;

        public void Initialize()
        {
        }

        public void Add(int amount)
        {
            if (amount <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(amount), amount, "Only positive amounts can be added.");
            }

            Coins = amount > int.MaxValue - Coins ? int.MaxValue : Coins + amount;
            OnCoinsChanged?.Invoke(Coins);
        }

        public bool TrySpend(int amount)
        {
            if (amount < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(amount), amount, "A cost cannot be negative.");
            }

            if (amount > Coins)
            {
                return false;
            }

            if (amount > 0)
            {
                Coins -= amount;
                OnCoinsChanged?.Invoke(Coins);
            }

            return true;
        }

        public void Dispose()
        {
            OnCoinsChanged = null;
        }
    }
}
