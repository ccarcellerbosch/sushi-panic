using System;
using System.Collections.Generic;
using SushiPanic.Domain.Save;

namespace SushiPanic.Domain.Economy
{
    public sealed class WalletService : IWalletService
    {
        public IReadOnlyList<Type> Dependencies => Array.Empty<Type>();

        public int Coins { get; private set; }

        public event Action<int> OnCoinsChanged;
        public event Action<int> OnSpendRefused;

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
                OnSpendRefused?.Invoke(amount);
                return false;
            }

            if (amount > 0)
            {
                Coins -= amount;
                OnCoinsChanged?.Invoke(Coins);
            }

            return true;
        }

        public void WriteTo(SaveData save) => save.Coins = Coins;

        public void ReadFrom(SaveData save)
        {
            SaveDataException.Require(save.Coins >= 0, "The save has a negative coin balance.");
            Coins = save.Coins;
        }

        public void Dispose()
        {
            OnCoinsChanged = null;
            OnSpendRefused = null;
        }
    }
}
