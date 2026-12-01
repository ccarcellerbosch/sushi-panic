using System;

namespace SushiPanic.Domain.Save
{
    /// <summary>A table in a save: its order, if any, and when its next customers or its VIP's patience are due.</summary>
    [Serializable]
    public sealed class TableSave
    {
        public bool HasOrder;

        /// <summary>One entry per dish of the order.</summary>
        public int[] DishChains = Array.Empty<int>();
        public int[] DishLevels = Array.Empty<int>();

        public int Reward;

        /// <summary>Zero for ordinary customers; a VIP's patience otherwise.</summary>
        public long PatienceTicks;

        public long NextArrivalUtcTicks;
        public long VipLeavesUtcTicks;
    }
}
