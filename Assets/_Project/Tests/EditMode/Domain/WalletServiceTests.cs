using System;
using System.Collections.Generic;
using NUnit.Framework;
using SushiPanic.Domain.Economy;

namespace SushiPanic.Tests.EditMode.Domain
{
    public sealed class WalletServiceTests
    {
        private WalletService _wallet;
        private List<int> _balances;

        [SetUp]
        public void SetUp()
        {
            _wallet = new WalletService();
            _balances = new List<int>();
            _wallet.OnCoinsChanged += _balances.Add;
        }

        [Test]
        public void Add_IncreasesTheBalance_AndAnnouncesIt()
        {
            _wallet.Add(40);
            _wallet.Add(2);

            Assert.That(_wallet.Coins, Is.EqualTo(42));
            Assert.That(_balances, Is.EqualTo(new[] { 40, 42 }));
        }

        [Test]
        public void TrySpend_WithEnoughCoins_Spends()
        {
            _wallet.Add(100);

            Assert.That(_wallet.TrySpend(60), Is.True);
            Assert.That(_wallet.Coins, Is.EqualTo(40));
        }

        [Test]
        public void TrySpend_WithoutEnoughCoins_ChangesNothing()
        {
            _wallet.Add(59);
            _balances.Clear();

            Assert.That(_wallet.TrySpend(60), Is.False);
            Assert.That(_wallet.Coins, Is.EqualTo(59));
            Assert.That(_balances, Is.Empty);
        }

        [Test]
        public void ARefusedPurchase_IsAnnounced_WithItsPrice()
        {
            int refusedPrice = 0;
            _wallet.OnSpendRefused += price => refusedPrice = price;
            _wallet.Add(10);

            _wallet.TrySpend(10);
            Assert.That(refusedPrice, Is.Zero, "a purchase that goes through is not refused");

            _wallet.TrySpend(60);
            Assert.That(refusedPrice, Is.EqualTo(60));
        }

        [TestCase(0)]
        [TestCase(-5)]
        public void Add_RefusesAmountsThatAreNotPositive(int amount)
        {
            Assert.That(() => _wallet.Add(amount), Throws.InstanceOf<ArgumentOutOfRangeException>());
        }

        [Test]
        public void Add_SaturatesInsteadOfOverflowing()
        {
            _wallet.Add(int.MaxValue - 1);
            _wallet.Add(10);

            Assert.That(_wallet.Coins, Is.EqualTo(int.MaxValue));
        }

        [Test]
        public void SellValue_And_NewDishBonus_FollowTheSpecFormulas()
        {
            int[] sellValues = { 1, 2, 4, 8, 16, 32, 64, 128 };
            for (int level = 1; level <= sellValues.Length; level++)
            {
                Assert.That(EconomyRules.SellValue(level), Is.EqualTo(sellValues[level - 1]), $"L{level}");
            }

            Assert.That(EconomyRules.NewDishBonus(3), Is.EqualTo(20));
        }

        [Test]
        public void OrderReward_FollowsTheSpecTable_AndBeatsSelling()
        {
            int[] rewards = { 8, 17, 35, 74, 156, 327, 686, 1441 };
            for (int level = 1; level <= rewards.Length; level++)
            {
                Assert.That(EconomyRules.OrderReward(level), Is.EqualTo(rewards[level - 1]), $"L{level}");
                Assert.That(EconomyRules.OrderReward(level), Is.GreaterThan(EconomyRules.SellValue(level)), $"L{level}");
            }
        }
    }
}
