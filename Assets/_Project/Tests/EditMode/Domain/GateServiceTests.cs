using System;
using System.Collections.Generic;
using NUnit.Framework;
using SushiPanic.Domain.Catalogue;
using SushiPanic.Domain.Gates;
using SushiPanic.Domain.Services;

namespace SushiPanic.Tests.EditMode.Domain
{
    public sealed class GateServiceTests
    {
        private const int Sushi = SpecCatalogue.Sushi;

        private DomainHarness _game;

        [SetUp]
        public void SetUp()
        {
            ServiceLocator.Clear();
            _game = new DomainHarness();
        }

        [TearDown]
        public void TearDown() => ServiceLocator.Clear();

        [Test]
        public void AtStart_TheFirstGateCapsEveryChainAtLevel2()
        {
            Assert.That(_game.Gates.HighestReachableLevel(SpecCatalogue.Sushi), Is.EqualTo(2));
            Assert.That(_game.Gates.HighestReachableLevel(SpecCatalogue.Noodle), Is.EqualTo(2));
            Assert.That(_game.Gates.TryGetNextGate(Sushi, out GateDefinition next), Is.True);
            Assert.That(next.IngredientId, Is.EqualTo("nori"));
        }

        [Test]
        public void Buy_TheNextGate_SpendsItsCost_AndRaisesTheLevelCap()
        {
            var bought = new List<int>();
            _game.Gates.OnGateBought += (chain, gate) => bought.Add(gate.Level);
            _game.Wallet.Add(100);

            Assert.That(_game.Gates.Buy(Sushi, 3), Is.EqualTo(GatePurchase.Bought));
            Assert.That(_game.Wallet.Coins, Is.EqualTo(40));
            Assert.That(_game.Gates.HighestReachableLevel(Sushi), Is.EqualTo(5));
            Assert.That(_game.Gates.HighestReachableLevel(SpecCatalogue.Noodle), Is.EqualTo(2), "Gates belong to one chain.");
            Assert.That(bought, Is.EqualTo(new[] { 3 }));
        }

        [Test]
        public void Buy_WithoutEnoughCoins_ChangesNothing()
        {
            _game.Wallet.Add(59);

            Assert.That(_game.Gates.Buy(Sushi, 3), Is.EqualTo(GatePurchase.NotEnoughCoins));
            Assert.That(_game.Wallet.Coins, Is.EqualTo(59));
            Assert.That(_game.Gates.HighestReachableLevel(Sushi), Is.EqualTo(2));
        }

        [Test]
        public void Buy_OutOfOrder_IsRefused()
        {
            _game.Wallet.Add(1000);

            Assert.That(_game.Gates.Buy(Sushi, 6), Is.EqualTo(GatePurchase.NotNextGate));
            Assert.That(_game.Wallet.Coins, Is.EqualTo(1000));
        }

        [Test]
        public void Buy_TheSameGateTwice_IsRefused()
        {
            _game.Wallet.Add(200);
            _game.Gates.Buy(Sushi, 3);

            Assert.That(_game.Gates.Buy(Sushi, 3), Is.EqualTo(GatePurchase.AlreadyBought));
            Assert.That(_game.Wallet.Coins, Is.EqualTo(140));
        }

        [Test]
        public void AfterEveryGate_TheWholeChainIsReachable()
        {
            _game.BuyAllGates(Sushi);

            Assert.That(_game.Gates.HighestReachableLevel(Sushi), Is.EqualTo(SpecCatalogue.LevelCount));
            Assert.That(_game.Gates.TryGetNextGate(Sushi, out _), Is.False);
        }

        [Test]
        public void Buy_ALevelThatIsNotAGate_Throws()
        {
            Assert.That(() => _game.Gates.Buy(Sushi, 4), Throws.InstanceOf<ArgumentException>());
        }
    }
}
