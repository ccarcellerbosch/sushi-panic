using System;

namespace SushiPanic.Domain.Save
{
    /// <summary>A station in a save. The recharge start is what makes charges come back while the app is closed.</summary>
    [Serializable]
    public sealed class StationSave
    {
        public bool Unlocked;
        public int Charges;
        public long RechargeStartUtcTicks;

        /// <summary>One level per upgrade, in the order of <see cref="Catalogue.UpgradeKind"/>.</summary>
        public int[] UpgradeLevels = Array.Empty<int>();
    }
}
