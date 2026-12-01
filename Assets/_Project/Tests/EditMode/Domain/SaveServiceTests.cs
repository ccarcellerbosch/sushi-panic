using System;
using NUnit.Framework;
using SushiPanic.Domain.Board;
using SushiPanic.Domain.Catalogue;
using SushiPanic.Domain.Orders;
using SushiPanic.Domain.Save;
using SushiPanic.Domain.Services;

namespace SushiPanic.Tests.EditMode.Domain
{
    /// <summary>Closing and reopening the game restores it (spec §15, Definition of Done 5).</summary>
    public sealed class SaveServiceTests
    {
        private const int Sushi = SpecCatalogue.Sushi;
        private const int Noodle = SpecCatalogue.Noodle;
        private const int SushiStation = SpecCatalogue.SushiStation;
        private const int NoodleStation = SpecCatalogue.NoodleStation;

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
        public void AFreshGame_SurvivesARoundTrip()
        {
            SaveData save = _game.Saves.Capture();

            DomainHarness restored = Reopen(save);

            Assert.That(restored.Wallet.Coins, Is.Zero);
            Assert.That(restored.Grid.EmptyCellCount, Is.EqualTo(restored.Grid.CellCount));
            Assert.That(restored.Stations.Charges(SushiStation), Is.EqualTo(15));
            Assert.That(restored.Stations.IsUnlocked(NoodleStation), Is.False);
        }

        [Test]
        public void EverythingTheDefinitionOfDoneLists_IsRestored()
        {
            PlayABit();
            SaveData save = _game.Saves.Capture();

            DomainHarness restored = Reopen(save);

            Assert.That(restored.Wallet.Coins, Is.EqualTo(_game.Wallet.Coins), "coins");
            for (int cell = 0; cell < _game.Grid.CellCount; cell++)
            {
                bool had = _game.Grid.TryGetItem(cell, out Item expected);
                Assert.That(restored.Grid.TryGetItem(cell, out Item actual), Is.EqualTo(had), $"cell {cell}");
                if (had)
                {
                    Assert.That(actual, Is.EqualTo(expected), $"cell {cell}");
                }
            }

            Assert.That(restored.Gates.HighestReachableLevel(Sushi), Is.EqualTo(5), "Nori was bought");
            Assert.That(restored.Stations.IsUnlocked(NoodleStation), Is.True, "Noodle was unlocked");
            Assert.That(restored.Stations.UpgradeLevel(SushiStation, UpgradeKind.Speed), Is.EqualTo(2), "upgrades");
            Assert.That(restored.Stations.Charges(SushiStation), Is.EqualTo(_game.Stations.Charges(SushiStation)), "charges");
            Assert.That(restored.Board.BestDiscoveredLevel(Sushi), Is.EqualTo(_game.Board.BestDiscoveredLevel(Sushi)), "discoveries");
        }

        [Test]
        public void ADishDiscoveredBeforeSaving_PaysNoBonusAgain()
        {
            _game.Board.TrySpawn(new Item(Sushi, 1), SpecCatalogue.SushiOutput, out _);
            SaveData save = _game.Saves.Capture();

            DomainHarness restored = Reopen(save);
            int coins = restored.Wallet.Coins;
            restored.Board.TrySpawn(new Item(Sushi, 1), SpecCatalogue.SushiOutput, out _);

            Assert.That(restored.Wallet.Coins, Is.EqualTo(coins));
            Assert.That(restored.Board.IsDiscovered(new Item(Sushi, 1)), Is.True);
            Assert.That(restored.Board.IsDiscovered(new Item(Sushi, 2)), Is.False);
        }

        [Test]
        public void ChargesComeBack_ForTheTimeTheAppWasClosed()
        {
            for (int tap = 0; tap < 10; tap++)
            {
                _game.Stations.Tap(SushiStation);
            }

            SaveData save = _game.Saves.Capture();

            // Closed for 12 seconds: three charges at 4 s each.
            DomainHarness restored = Reopen(save, closedFor: TimeSpan.FromSeconds(12));
            restored.Stations.Tick();

            Assert.That(restored.Stations.Charges(SushiStation), Is.EqualTo(5 + 3));
        }

        [Test]
        public void SeatedCustomers_AreStillThere_AndTheTutorialOrderIsNotRepeated()
        {
            _game.Clock.AdvanceSeconds(4);
            _game.Orders.Tick();
            SaveData save = _game.Saves.Capture();

            DomainHarness restored = Reopen(save);

            Assert.That(restored.Orders.TryGetOrder(0, out Order order), Is.True);
            Assert.That(order[0], Is.EqualTo(new Item(Sushi, 2)));
            Assert.That(save.Orders.IsFirstOrderPending, Is.False);
        }

        [Test]
        public void AVipWhoseTimeRanOutWhileTheAppWasClosed_LeavesOnTheNextTick()
        {
            SaveData save = _game.Saves.Capture();
            save.Orders.Tables[0] = new TableSave
            {
                HasOrder = true,
                DishChains = new[] { Sushi },
                DishLevels = new[] { 2 },
                Reward = 51,
                PatienceTicks = TimeSpan.FromSeconds(45).Ticks,
                VipLeavesUtcTicks = (DomainHarness.Start + TimeSpan.FromSeconds(45)).Ticks,
                NextArrivalUtcTicks = DomainHarness.Start.Ticks,
            };

            DomainHarness restored = Reopen(save, closedFor: TimeSpan.FromMinutes(5));
            Assert.That(restored.Orders.TryGetOrder(0, out Order vip) && vip.IsVip, Is.True);

            restored.Orders.Tick();

            Assert.That(restored.Orders.TryGetOrder(0, out _), Is.False);
        }

        [Test]
        public void ASaveFromANewerBuild_IsRefused()
        {
            SaveData save = _game.Saves.Capture();
            save.Version = SaveData.CurrentVersion + 1;

            Assert.That(() => Reopen(save), Throws.TypeOf<SaveDataException>().With.Message.Contains("version"));
        }

        [TestCase("off the board")]
        [TestCase("doesn't exist")]
        [TestCase("two items in one cell")]
        [TestCase("stations")]
        [TestCase("more charges")]
        [TestCase("tables")]
        [TestCase("gates")]
        [TestCase("negative coin")]
        public void ADamagedSave_IsRefused_SayingWhy(string problem)
        {
            SaveData save = _game.Saves.Capture();
            Damage(save, problem);

            Assert.That(() => Reopen(save), Throws.TypeOf<SaveDataException>().With.Message.Contains(problem));
        }

        private void PlayABit()
        {
            _game.Wallet.Add(1000);
            _game.Gates.Buy(Sushi, 3);
            _game.Stations.Unlock(NoodleStation);
            _game.Stations.Upgrade(SushiStation, UpgradeKind.Speed);
            for (int tap = 0; tap < 6; tap++)
            {
                _game.Stations.Tap(SushiStation);
            }

            _game.Stations.Tap(NoodleStation);
            _game.Board.TrySpawn(new Item(Noodle, 4), SpecCatalogue.SushiOutput, out _);
        }

        private static void Damage(SaveData save, string problem)
        {
            switch (problem)
            {
                case "off the board":
                    save.Cells = new[] { new CellSave { Cell = 99, Chain = Sushi, Level = 1 } };
                    break;
                case "doesn't exist":
                    save.Cells = new[] { new CellSave { Cell = 0, Chain = Sushi, Level = 16 } };
                    break;
                case "two items in one cell":
                    save.Cells = new[] { new CellSave { Cell = 0, Chain = Sushi, Level = 1 }, new CellSave { Cell = 0, Chain = Noodle, Level = 1 } };
                    break;
                case "stations":
                    save.Stations = new[] { save.Stations[0] };
                    break;
                case "more charges":
                    save.Stations[SushiStation].Charges = 99;
                    break;
                case "tables":
                    save.Orders.Tables = new TableSave[0];
                    break;
                case "gates":
                    save.BoughtGates = new[] { 9, 0 };
                    break;
                case "negative coin":
                    save.Coins = -1;
                    break;
            }
        }

        /// <summary>Starts a new game, as the app does after being killed, and loads the save into it.</summary>
        private static DomainHarness Reopen(SaveData save, TimeSpan closedFor = default)
        {
            ServiceLocator.Clear();
            var reopened = new DomainHarness();
            reopened.Clock.Advance(closedFor);
            reopened.Saves.Restore(save);
            return reopened;
        }
    }
}
