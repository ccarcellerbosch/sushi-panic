using System;

namespace SushiPanic.Domain.Save
{
    /// <summary>
    /// Everything a game restores after the app is killed (spec §15 DoD 5). A plain data contract with public fields,
    /// so any JSON serializer can write it; times are UTC ticks, since JSON has no date type. Bump
    /// <see cref="CurrentVersion"/> whenever the shape changes, and teach <see cref="SaveService"/> to read the old one.
    /// </summary>
    [Serializable]
    public sealed class SaveData
    {
        public const int CurrentVersion = 3;

        /// <summary>Version 2 added <see cref="Furniture"/>; a version 1 save loads with the starting furniture.</summary>
        public const int FirstVersionWithFurniture = 2;

        /// <summary>Version 3 added <see cref="TutorialDone"/>; an older save has finished the tutorial.</summary>
        public const int FirstVersionWithTutorial = 3;

        public int Version = CurrentVersion;
        public long SavedAtUtcTicks;
        public int Coins;

        /// <summary>Gates bought per chain; they are bought in order, so a count is enough.</summary>
        public int[] BoughtGates = Array.Empty<int>();

        /// <summary>Occupied cells only.</summary>
        public CellSave[] Cells = Array.Empty<CellSave>();

        /// <summary>Per chain, bit n − 1 set when level n has been discovered.</summary>
        public int[] DiscoveredLevels = Array.Empty<int>();

        public StationSave[] Stations = Array.Empty<StationSave>();
        public OrderProgressSave Orders = new OrderProgressSave();

        /// <summary>Not in a version 1 save; whatever a reader fills in there is ignored.</summary>
        public FurnitureSave Furniture;

        /// <summary>The tutorial's beats done, one bit per step.</summary>
        public int TutorialDone;
    }
}
