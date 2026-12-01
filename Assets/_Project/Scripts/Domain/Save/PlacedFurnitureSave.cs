using System;

namespace SushiPanic.Domain.Save
{
    /// <summary>A piece of furniture on the floor, in a save.</summary>
    [Serializable]
    public sealed class PlacedFurnitureSave
    {
        public int Furniture;
        public int X;
        public int Y;
        public int QuarterTurns;

        /// <summary>For a table, its order slot, so its customers stay with it; -1 otherwise.</summary>
        public int TableSlot = -1;
    }
}
