using System;
using System.Collections.Generic;
using NUnit.Framework;
using SushiPanic.Domain.Services;

namespace SushiPanic.Tests.EditMode.Domain
{
    public sealed class LazyServiceTests
    {
        private interface IThing : IService
        {
        }

        [SetUp]
        public void SetUp() => ServiceLocator.Clear();

        [TearDown]
        public void TearDown() => ServiceLocator.Clear();

        [Test]
        public void CreatingIt_ResolvesNothing()
        {
            var lazy = new LazyService<IThing>();

            Assert.That(lazy.IsResolved, Is.False);
        }

        [Test]
        public void Value_ResolvesOnFirstUse_FromTheRegistry()
        {
            var thing = new Thing();
            ServiceLocator.Register<IThing>(thing);
            ServiceLocator.InitializeAll();
            var lazy = new LazyService<IThing>();

            Assert.That(lazy.Value, Is.SameAs(thing));
            Assert.That(lazy.IsResolved, Is.True);
        }

        [Test]
        public void Value_IsCached_AndSurvivesTheRegistryBeingCleared()
        {
            var thing = new Thing();
            ServiceLocator.Register<IThing>(thing);
            ServiceLocator.InitializeAll();
            var lazy = new LazyService<IThing>();
            _ = lazy.Value;

            ServiceLocator.Clear();

            // Teardown code can still unsubscribe from the instance it subscribed to.
            Assert.That(lazy.Value, Is.SameAs(thing));
        }

        [Test]
        public void Value_ForAMissingService_Throws()
        {
            ServiceLocator.InitializeAll();
            var lazy = new LazyService<IThing>();

            Assert.That(() => lazy.Value, Throws.InvalidOperationException);
            Assert.That(lazy.IsResolved, Is.False);
        }

        private sealed class Thing : IThing
        {
            public IReadOnlyList<Type> Dependencies => Array.Empty<Type>();

            public void Initialize()
            {
            }

            public void Dispose()
            {
            }
        }
    }
}
