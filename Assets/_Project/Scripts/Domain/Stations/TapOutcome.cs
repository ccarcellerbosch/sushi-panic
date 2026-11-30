namespace SushiPanic.Domain.Stations
{
    public enum TapOutcome
    {
        /// <summary>One charge was used and at least one item landed on the board.</summary>
        Spawned,

        Locked,
        NoCharges,

        /// <summary>No empty cell. No charge was used (spec §5).</summary>
        BoardFull,
    }
}
