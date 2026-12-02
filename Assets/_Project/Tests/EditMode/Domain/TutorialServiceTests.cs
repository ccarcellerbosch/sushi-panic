using System.Collections.Generic;
using NUnit.Framework;
using SushiPanic.Domain.Board;
using SushiPanic.Domain.Catalogue;
using SushiPanic.Domain.Floor;
using SushiPanic.Domain.Save;
using SushiPanic.Domain.Services;
using SushiPanic.Domain.Tutorial;

namespace SushiPanic.Tests.EditMode.Domain
{
    /// <summary>
    /// The tutorial's beats (spec §8, §15 DoD 1): cook, merge, serve, upgrade, decorate. The station's draws are
    /// scripted to cook the level-1 dish every time.
    /// </summary>
    public sealed class TutorialServiceTests
    {
        private const int SushiStation = SpecCatalogue.SushiStation;

        private DomainHarness _game;
        private List<TutorialStep> _changes;

        [SetUp]
        public void SetUp()
        {
            ServiceLocator.Clear();
            _game = new DomainHarness(new ScriptedRandom(0, 0, 0, 0, 0, 0));
            _changes = new List<TutorialStep>();
            _game.Tutorial.OnStepChanged += step => _changes.Add(step);
        }

        [TearDown]
        public void TearDown() => ServiceLocator.Clear();

        private ITutorialService Tutorial => _game.Tutorial;

        [Test]
        public void ANewGame_StartsByCooking()
        {
            Assert.That(Tutorial.Current, Is.EqualTo(TutorialStep.Cook));
            Assert.That(Tutorial.IsReady, Is.True);
        }

        [Test]
        public void TwoDishesThatMerge_TurnCookingIntoMerging_AndShowThePair()
        {
            Cook();

            Assert.That(Tutorial.Current, Is.EqualTo(TutorialStep.Merge));
            Assert.That(Tutorial.TryGetMergePair(out int from, out int into), Is.True);
            Assert.That(_game.ItemAt(from), Is.EqualTo(_game.ItemAt(into)));
            Assert.That(_changes, Is.EqualTo(new[] { TutorialStep.Merge }));
        }

        [Test]
        public void AMerge_LeadsToServing_WhichIsReadyOnceTheOrderCanBeServed()
        {
            Cook();
            Merge();

            Assert.That(Tutorial.Current, Is.EqualTo(TutorialStep.Serve));
            Assert.That(Tutorial.IsReady, Is.False, "nobody has ordered yet");

            BringTheFirstCustomer();

            Assert.That(Tutorial.TryGetServableTable(out int table), Is.True, "the scripted first order is the first merge");
            Assert.That(table, Is.Zero);
        }

        [Test]
        public void ServingLeadsToUpgrading_ReadyOnlyWithTheCoinsForOne()
        {
            Cook();
            Merge();
            BringTheFirstCustomer();
            _game.Orders.Serve(0);

            Assert.That(Tutorial.Current, Is.EqualTo(TutorialStep.Upgrade));

            // The order and the new-dish bonus have paid something: spend it, to see the hint wait for coins.
            _game.Wallet.TrySpend(_game.Wallet.Coins);
            Assert.That(Tutorial.IsReady, Is.False);

            _game.Wallet.Add(100);
            Assert.That(Tutorial.IsReady, Is.True);
        }

        [Test]
        public void UpgradingLeadsToDecorating_AndADecorationFinishesTheTutorial()
        {
            Cook();
            Merge();
            BringTheFirstCustomer();
            _game.Orders.Serve(0);
            _game.Wallet.Add(1000);
            _game.Stations.Upgrade(SushiStation, UpgradeKind.Capacity);

            Assert.That(Tutorial.Current, Is.EqualTo(TutorialStep.Decorate));
            Assert.That(Tutorial.IsReady, Is.True);

            _game.Floor.Buy(SpecCatalogue.Bamboo);
            _game.Floor.Place(new FurniturePlacement(SpecCatalogue.Bamboo, new FloorCell(0, 18), 0), out _);

            Assert.That(Tutorial.Current, Is.EqualTo(TutorialStep.Done));
            Assert.That(Tutorial.IsReady, Is.False);
        }

        [Test]
        public void ABeatDoneEarly_IsNeverAskedFor()
        {
            _game.Wallet.Add(1000);
            _game.Stations.Upgrade(SushiStation, UpgradeKind.Capacity);
            Cook();
            Merge();
            BringTheFirstCustomer();
            _game.Orders.Serve(0);

            Assert.That(Tutorial.Current, Is.EqualTo(TutorialStep.Decorate));
        }

        [Test]
        public void Progress_SurvivesASave()
        {
            Cook();
            Merge();
            SaveData save = _game.Saves.Capture();

            ServiceLocator.Clear();
            var reopened = new DomainHarness();
            reopened.Saves.Restore(save);

            Assert.That(reopened.Tutorial.Current, Is.EqualTo(TutorialStep.Serve));
        }

        [Test]
        public void AGameSavedBeforeTheTutorial_HasNothingToLearn()
        {
            SaveData save = _game.Saves.Capture();
            save.Version = SaveData.FirstVersionWithTutorial - 1;

            ServiceLocator.Clear();
            var reopened = new DomainHarness();
            reopened.Saves.Restore(save);

            Assert.That(reopened.Tutorial.Current, Is.EqualTo(TutorialStep.Done));
        }

        [Test]
        public void ADamagedProgress_IsRefused()
        {
            SaveData save = _game.Saves.Capture();
            save.TutorialDone = 99;

            ServiceLocator.Clear();
            var reopened = new DomainHarness();

            Assert.That(() => reopened.Saves.Restore(save), Throws.TypeOf<SaveDataException>().With.Message.Contains("tutorial"));
        }

        [Test]
        public void AskingEveryFrame_AllocatesNothing()
        {
            Cook();

            NoAllocation.Assert(() =>
            {
                _ = Tutorial.Current;
                _ = Tutorial.IsReady;
                Tutorial.TryGetMergePair(out _, out _);
            });
        }

        private void Cook()
        {
            _game.Stations.Tap(SushiStation);
            _game.Stations.Tap(SushiStation);
        }

        private void Merge()
        {
            Assert.That(Tutorial.TryGetMergePair(out int from, out int into), Is.True);
            Assert.That(_game.Board.Drop(from, DropTarget.OnCell(into)), Is.EqualTo(DropOutcome.Merged));
        }

        private void BringTheFirstCustomer()
        {
            _game.Clock.AdvanceSeconds(SpecCatalogue.ArrivalDelay.TotalSeconds);
            _game.Orders.Tick();
        }
    }
}
