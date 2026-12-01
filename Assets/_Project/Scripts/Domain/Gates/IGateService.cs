using System;
using SushiPanic.Domain.Catalogue;
using SushiPanic.Domain.Save;
using SushiPanic.Domain.Services;

namespace SushiPanic.Domain.Gates
{
    /// <summary>The ingredients the player has bought for each chain (spec §6). Purchases are permanent and happen in order.</summary>
    public interface IGateService : IService, ISaveParticipant
    {
        /// <summary>Args: chain index, the gate bought.</summary>
        event Action<int, GateDefinition> OnGateBought;

        /// <summary>Highest level of the chain the player can make: just below the first gate not bought yet.</summary>
        int HighestReachableLevel(int chain);

        /// <summary>The next gate to buy in the chain. False once every gate is bought.</summary>
        bool TryGetNextGate(int chain, out GateDefinition gate);

        /// <summary>Buys the gate at <paramref name="gateLevel"/> if it is the next one and the wallet covers it.</summary>
        GatePurchase Buy(int chain, int gateLevel);
    }
}
