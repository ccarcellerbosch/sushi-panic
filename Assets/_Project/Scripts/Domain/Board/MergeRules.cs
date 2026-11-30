namespace SushiPanic.Domain.Board
{
    /// <summary>What happens when an item is dropped on another item (spec §4, drop rules). A pure function.</summary>
    public static class MergeRules
    {
        /// <param name="dragged">The item the player dropped.</param>
        /// <param name="target">The item already in the target cell.</param>
        /// <param name="chainLevelCount">Number of levels in the dragged item's chain.</param>
        /// <param name="highestReachableLevel">Highest level of that chain the player can make without buying another gate.</param>
        public static DropOutcome Decide(Item dragged, Item target, int chainLevelCount, int highestReachableLevel)
        {
            // Different items, or two of the final dish: nothing to make, so they trade places.
            if (dragged != target || dragged.Level >= chainLevelCount)
            {
                return DropOutcome.Swapped;
            }

            return dragged.Level + 1 > highestReachableLevel ? DropOutcome.GateLocked : DropOutcome.Merged;
        }
    }
}
