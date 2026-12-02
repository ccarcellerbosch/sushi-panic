namespace TutorialKit
{
    /// <summary>
    /// A game event a step can wait for. The game fires it from its own event handler, for example
    /// <c>board.OnItemsMerged += (from, into, item) => merged.Fire();</c>, and a step waiting on it ends. A step resets
    /// it when it starts, so an earlier fire doesn't count.
    /// </summary>
    public sealed class TutorialTrigger
    {
        public bool HasFired { get; private set; }

        public void Fire() => HasFired = true;

        public void Reset() => HasFired = false;
    }
}
