using System;
using System.Collections.Generic;
using NUnit.Framework;
using SushiPanic.Domain.Services;

namespace SushiPanic.Tests.EditMode.Domain
{
    public sealed class ServiceLocatorTests
    {
        private readonly List<string> _log = new List<string>();

        private interface IFirst : IService
        {
        }

        private interface ISecond : IService
        {
        }

        [SetUp]
        public void SetUp()
        {
            ServiceLocator.Clear();
            _log.Clear();
        }

        [TearDown]
        public void TearDown() => ServiceLocator.Clear();

        [Test]
        public void GetService_ReturnsTheRegisteredService_AfterInitializeAll()
        {
            var first = new Probe("first", _log);
            ServiceLocator.Register<IFirst>(first);
            ServiceLocator.InitializeAll();

            Assert.That(ServiceLocator.GetService<IFirst>(), Is.SameAs(first));
        }

        [Test]
        public void GetService_ThrowsForAnInterfaceNobodyRegistered()
        {
            ServiceLocator.InitializeAll();

            Assert.That(() => ServiceLocator.GetService<IFirst>(),
                Throws.InvalidOperationException.With.Message.Contains("not registered"));
        }

        [Test]
        public void GetService_ThrowsBeforeInitializeAll()
        {
            ServiceLocator.Register<IFirst>(new Probe("first", _log));

            Assert.That(() => ServiceLocator.GetService<IFirst>(),
                Throws.InvalidOperationException.With.Message.Contains("InitializeAll"));
        }

        [Test]
        public void Register_RefusesASecondServiceForTheSameInterface()
        {
            ServiceLocator.Register<IFirst>(new Probe("first", _log));

            Assert.That(() => ServiceLocator.Register<IFirst>(new Probe("again", _log)), Throws.InvalidOperationException);
        }

        [Test]
        public void Register_RefusesAConcreteClassAsTheKey()
        {
            Assert.That(() => ServiceLocator.Register(new Probe("first", _log)), Throws.ArgumentException);
        }

        [Test]
        public void InitializeAll_InitializesDependenciesFirst_WhateverTheRegistrationOrder()
        {
            ServiceLocator.Register<IFirst>(new Probe("first", _log, typeof(ISecond)));
            ServiceLocator.Register<ISecond>(new Probe("second", _log));

            ServiceLocator.InitializeAll();

            Assert.That(_log, Is.EqualTo(new[] { "init second", "init first" }));
        }

        [Test]
        public void InitializeAll_ReportsACycle()
        {
            ServiceLocator.Register<IFirst>(new Probe("first", _log, typeof(ISecond)));
            ServiceLocator.Register<ISecond>(new Probe("second", _log, typeof(IFirst)));

            Assert.That(() => ServiceLocator.InitializeAll(),
                Throws.InvalidOperationException.With.Message.Contains("IFirst -> ISecond -> IFirst"));
        }

        [Test]
        public void InitializeAll_ReportsAMissingDependency()
        {
            ServiceLocator.Register<IFirst>(new Probe("first", _log, typeof(ISecond)));

            Assert.That(() => ServiceLocator.InitializeAll(),
                Throws.InvalidOperationException.With.Message.Contains("ISecond, which is not registered"));
        }

        [Test]
        public void ResolvingAServiceMissingFromDependencies_DuringInitialize_Throws()
        {
            // ISecond is registered and initialised first, so only the declaration check can catch this.
            ServiceLocator.Register<ISecond>(new Probe("second", _log));
            ServiceLocator.Register<IFirst>(new Probe("first", _log) { OnInitialize = () => ServiceLocator.GetService<ISecond>() });

            Assert.That(() => ServiceLocator.InitializeAll(),
                Throws.InvalidOperationException.With.Message.Contains("without listing it in its Dependencies"));
        }

        [Test]
        public void Clear_DisposesInReverseInitializationOrder_AndEmptiesTheRegistry()
        {
            ServiceLocator.Register<IFirst>(new Probe("first", _log, typeof(ISecond)));
            ServiceLocator.Register<ISecond>(new Probe("second", _log));
            ServiceLocator.InitializeAll();
            _log.Clear();

            ServiceLocator.Clear();

            Assert.That(_log, Is.EqualTo(new[] { "dispose first", "dispose second" }));
            Assert.That(() => ServiceLocator.GetService<IFirst>(), Throws.InvalidOperationException);
        }

        private sealed class Probe : IFirst, ISecond
        {
            private readonly string _name;
            private readonly List<string> _log;

            public Probe(string name, List<string> log, params Type[] dependencies)
            {
                _name = name;
                _log = log;
                Dependencies = dependencies;
            }

            public IReadOnlyList<Type> Dependencies { get; }
            public Action OnInitialize { get; set; }

            public void Initialize()
            {
                OnInitialize?.Invoke();
                _log.Add("init " + _name);
            }

            public void Dispose() => _log.Add("dispose " + _name);
        }
    }
}
