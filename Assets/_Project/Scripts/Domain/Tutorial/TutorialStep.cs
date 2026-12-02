namespace SushiPanic.Domain.Tutorial
{
    /// <summary>
    /// The first session's beats (spec §8 and §15, DoD 1), in the order the tutorial points them out: cook, merge,
    /// serve, upgrade, decorate. The Nori gate needs no step: its prompt opens by itself on the first locked merge.
    /// </summary>
    public enum TutorialStep
    {
        Cook = 0,
        Merge = 1,
        Serve = 2,
        Upgrade = 3,
        Decorate = 4,
        Done = 5,
    }
}
