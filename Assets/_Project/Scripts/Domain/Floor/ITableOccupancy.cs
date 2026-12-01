namespace SushiPanic.Domain.Floor
{
    /// <summary>
    /// Tells the floor which tables have customers, so it never moves or stores one under them. The orders implement
    /// it and register themselves, since the floor can't depend on the orders, which depend on it.
    /// </summary>
    public interface ITableOccupancy
    {
        bool IsTableInUse(int tableSlot);
    }
}
