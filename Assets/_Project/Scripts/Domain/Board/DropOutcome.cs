namespace SushiPanic.Domain.Board
{
    /// <summary>What a drop did (spec §4, drop rules).</summary>
    public enum DropOutcome
    {
        /// <summary>The item moved to an empty cell.</summary>
        Moved,

        /// <summary>Two equal items became one item of the next level, in the target cell.</summary>
        Merged,

        /// <summary>The two items traded cells.</summary>
        Swapped,

        /// <summary>The merge needs an ingredient the player has not bought. Nothing changed; show the gate prompt.</summary>
        GateLocked,

        /// <summary>The item was sold. The sale can be undone for a short time.</summary>
        Sold,

        /// <summary>Nothing changed; the item goes back to its cell.</summary>
        Returned,
    }
}
