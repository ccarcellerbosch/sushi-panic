using NUnit.Framework;

namespace SushiPanic.Tests.EditMode
{
    /// <summary>The zero-allocation checks only prove something if they can fail.</summary>
    public sealed class NoAllocationTests
    {
        private static object _sink;

        [Test]
        public void CodeThatAllocates_FailsTheCheck()
        {
            Assert.Throws<AssertionException>(() => NoAllocation.Assert(() => _sink = new int[4]));
        }

        [Test]
        public void CodeThatOnlyAllocatesTheFirstTime_PassesTheCheck()
        {
            _sink = null;

            NoAllocation.Assert(() => _sink ??= new int[4]);
        }
    }
}
