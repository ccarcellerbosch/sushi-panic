using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using SushiPanic.Domain.Catalogue;
using SushiPanic.Domain.Economy;
using SushiPanic.Domain.Save;
using SushiPanic.Domain.Services;

namespace SushiPanic.Domain.Gates
{
    public sealed class GateService : IGateService
    {
        private static readonly Type[] DependsOn = { typeof(IWalletService) };

        private readonly ChainDefinition[] _chains;

        // Gates are bought in order, so a count per chain is the whole state.
        private readonly int[] _boughtCounts;

        private IWalletService _wallet;

        public GateService(IEnumerable<ChainDefinition> chains)
        {
            _chains = chains?.ToArray() ?? throw new ArgumentNullException(nameof(chains));
            _boughtCounts = new int[_chains.Length];
        }

        public IReadOnlyList<Type> Dependencies => DependsOn;

        public event Action<int, GateDefinition> OnGateBought;

        public void Initialize()
        {
            _wallet = ServiceLocator.GetService<IWalletService>();
        }

        public int HighestReachableLevel(int chain)
        {
            ChainDefinition definition = Chain(chain);
            int bought = _boughtCounts[chain];
            return bought < definition.Gates.Count ? definition.Gates[bought].Level - 1 : definition.LevelCount;
        }

        public bool TryGetNextGate(int chain, out GateDefinition gate)
        {
            ChainDefinition definition = Chain(chain);
            int bought = _boughtCounts[chain];
            gate = bought < definition.Gates.Count ? definition.Gates[bought] : default;
            return bought < definition.Gates.Count;
        }

        public GatePurchase Buy(int chain, int gateLevel)
        {
            ChainDefinition definition = Chain(chain);
            int index = IndexOfGate(definition, gateLevel);
            int bought = _boughtCounts[chain];

            if (index < bought)
            {
                return GatePurchase.AlreadyBought;
            }

            if (index > bought)
            {
                return GatePurchase.NotNextGate;
            }

            GateDefinition gate = definition.Gates[index];
            if (!_wallet.TrySpend(gate.Cost))
            {
                return GatePurchase.NotEnoughCoins;
            }

            _boughtCounts[chain] = bought + 1;
            OnGateBought?.Invoke(chain, gate);
            return GatePurchase.Bought;
        }

        public void WriteTo(SaveData save) => save.BoughtGates = (int[])_boughtCounts.Clone();

        public void ReadFrom(SaveData save)
        {
            int[] bought = save.BoughtGates;
            SaveDataException.Require(bought != null && bought.Length == _chains.Length, "The save's gates don't match the chains.");
            for (int chain = 0; chain < _chains.Length; chain++)
            {
                SaveDataException.Require(bought[chain] >= 0 && bought[chain] <= _chains[chain].Gates.Count,
                    "The save has bought gates that chain '" + _chains[chain].Id + "' doesn't have.");
            }

            Array.Copy(bought, _boughtCounts, _chains.Length);
        }

        public void Dispose()
        {
            OnGateBought = null;
        }

        private ChainDefinition Chain(int chain)
        {
            if (chain < 0 || chain >= _chains.Length)
            {
                throw new ArgumentOutOfRangeException(nameof(chain), chain, "No chain has this index.");
            }

            return _chains[chain];
        }

        private static int IndexOfGate(ChainDefinition chain, int level)
        {
            for (int index = 0; index < chain.Gates.Count; index++)
            {
                if (chain.Gates[index].Level == level)
                {
                    return index;
                }
            }

            throw new ArgumentException(
                "Level " + level.ToString(CultureInfo.InvariantCulture) + " of chain '" + chain.Id + "' is not a gate.", nameof(level));
        }
    }
}
