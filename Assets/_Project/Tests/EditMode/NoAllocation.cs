using NUnit.Framework;
using UnityEngine.TestTools.Constraints;
using Is = UnityEngine.TestTools.Constraints.Is;

namespace SushiPanic.Tests.EditMode
{
    /// <summary>
    /// Checks the spec's "0 B of GC per gameplay frame" on the code that runs every frame or on every finger move.
    /// The action runs once untimed first, so one-off costs (JIT, static and generic initialisation) don't count.
    /// </summary>
    public static class NoAllocation
    {
        public static void Assert(TestDelegate action)
        {
            action();
            NUnit.Framework.Assert.That(action, Is.Not.AllocatingGCMemory());
        }
    }
}
