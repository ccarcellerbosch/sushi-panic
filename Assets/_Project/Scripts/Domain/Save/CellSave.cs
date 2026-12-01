using System;

namespace SushiPanic.Domain.Save
{
    /// <summary>An item on the board, in a save.</summary>
    [Serializable]
    public sealed class CellSave
    {
        public int Cell;
        public int Chain;
        public int Level;
    }
}
