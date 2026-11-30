namespace SushiPanic.Domain.Catalogue
{
    /// <summary>An ingredient bought once per chain to reach <see cref="Level"/> and every level after it (spec §6).</summary>
    public readonly struct GateDefinition
    {
        public GateDefinition(int level, int cost, string ingredientId)
        {
            Level = level;
            Cost = cost;
            IngredientId = ingredientId;
        }

        public int Level { get; }
        public int Cost { get; }
        public string IngredientId { get; }
    }
}
