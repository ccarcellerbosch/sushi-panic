namespace SushiPanic.Game.Feedback
{
    /// <summary>The particle effects of the feedback matrix (spec §12).</summary>
    public enum VfxCue
    {
        /// <summary>A soft white puff: a station makes a dish.</summary>
        Puff = 0,

        /// <summary>A red flash: a station refuses a tap.</summary>
        Refusal = 1,

        /// <summary>A ring on a cell: the one a dragged dish would merge with, and the one a merge lands on.</summary>
        Ring = 2,

        /// <summary>Sparkles flying out: a merge (played with <see cref="Ring"/>).</summary>
        Sparkles = 3,

        /// <summary>Confetti falling from the top of the screen: a new dish.</summary>
        Confetti = 4,

        /// <summary>A burst of stars: an ingredient bought.</summary>
        Burst = 5,

        /// <summary>Hearts rising from a table: an order served.</summary>
        Hearts = 6,

        /// <summary>Coins popping up from a table: the bill paid.</summary>
        Coins = 7,

        /// <summary>Rings rising round a station: an upgrade or an unlock.</summary>
        LevelUp = 8,

        /// <summary>A puff of dust at floor level: furniture lands.</summary>
        Dust = 9,
    }
}
