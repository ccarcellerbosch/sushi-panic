namespace SushiPanic.Domain.Catalogue
{
    /// <summary>The four station upgrades (spec §5). The values index arrays, so keep them dense and starting at 0.</summary>
    public enum UpgradeKind
    {
        Speed = 0,
        Capacity = 1,
        Quantity = 2,
        Quality = 3,
    }
}
