using System;
using System.Collections.Generic;
using NUnit.Framework;
using SushiPanic.Feel;

namespace SushiPanic.Tests.EditMode.Feel
{
    public sealed class PoolTests
    {
        private List<string> _log;
        private int _created;
        private Pool<Thing> _pool;

        [SetUp]
        public void SetUp()
        {
            _log = new List<string>();
            _created = 0;
            _pool = new Pool<Thing>(Create, thing => _log.Add("get"), thing => _log.Add("release"), capacity: 4);
        }

        [Test]
        public void Prewarm_CreatesObjectsAtRest()
        {
            _pool.Prewarm(3);

            Assert.That(_created, Is.EqualTo(3));
            Assert.That(_log, Is.EqualTo(new[] { "release", "release", "release" }));
        }

        [Test]
        public void Prewarm_OnlyTopsUp()
        {
            _pool.Prewarm(2);
            _pool.Prewarm(3);

            Assert.That(_created, Is.EqualTo(3));
        }

        [Test]
        public void ReleasedObjects_AreReused()
        {
            Thing first = _pool.Get();
            _pool.Release(first);

            Assert.That(_pool.Get(), Is.SameAs(first));
            Assert.That(_created, Is.EqualTo(1));
        }

        [Test]
        public void EmptyPool_CreatesMoreInsteadOfFailing()
        {
            _pool.Prewarm(1);

            Thing first = _pool.Get();
            Thing second = _pool.Get();

            Assert.That(second, Is.Not.SameAs(first));
            Assert.That(_created, Is.EqualTo(2));
        }

        [Test]
        public void ReleasingTwice_Throws()
        {
            Thing thing = _pool.Get();
            _pool.Release(thing);

            Assert.Throws<InvalidOperationException>(() => _pool.Release(thing));
        }

        [Test]
        public void ReleasingNull_Throws()
        {
            Assert.Throws<ArgumentNullException>(() => _pool.Release(null));
        }

        [Test]
        public void CreateReturningNull_Throws()
        {
            var pool = new Pool<Thing>(() => null, null, null, capacity: 1);

            Assert.Throws<InvalidOperationException>(() => pool.Get());
        }

        [Test]
        public void GetAndRelease_AllocateNothing_OnceWarm()
        {
            var pool = new Pool<Thing>(() => new Thing(), null, null, capacity: 2);
            pool.Prewarm(2);

            NoAllocation.Assert(() =>
            {
                Thing thing = pool.Get();
                pool.Release(thing);
            });
        }

        private Thing Create()
        {
            _created++;
            return new Thing();
        }

        private sealed class Thing
        {
        }
    }
}
