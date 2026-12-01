using System;

namespace SushiPanic.Domain.Save
{
    /// <summary>The furniture on the floor and in the inventory, in a save. Absent from version 1 saves.</summary>
    [Serializable]
    public sealed class FurnitureSave
    {
        public PlacedFurnitureSave[] Placed = Array.Empty<PlacedFurnitureSave>();

        /// <summary>Per furniture kind: pieces in the inventory.</summary>
        public int[] Owned = Array.Empty<int>();

        /// <summary>Per furniture kind: pieces bought from the shop, for its limits.</summary>
        public int[] Bought = Array.Empty<int>();
    }
}
