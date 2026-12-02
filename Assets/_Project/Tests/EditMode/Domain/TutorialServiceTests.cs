using NUnit.Framework;
using SushiPanic.Domain.Board;
using SushiPanic.Domain.Catalogue;
using SushiPanic.Domain.Save;
using SushiPanic.Domain.Services;
using SushiPanic.Domain.Tutorial;

namespace SushiPanic.Tests.EditMode.Domain
{
    /// <summary>
    /// The tutorial's side of the rules (spec §8, §15 DoD 1): its saved progress, and the answers the chapters ask
    /// for. The station's draws are scripted to cook the level-1 dish every time.
    /// </summary>
    public sealed class TutorialServiceTests
    {
        private const int SushiStation = SpecCatalogue.SushiStation;

        // The spec's cheapest first upgrade and decoration.
        private const int CapacityLevel2Cost = 30;
        private const int BambooPrice = 40;

        private DomainHarness _game;

        [SetUp]
        public void SetUp()
        {
            ServiceLocator.Clear();
            _game = new DomainHarness(new ScriptedRandom(0, 0, 0, 0, 0, 0));
        }

        [TearDown]
        public void TearDown() => ServiceLocator.Clear();

        private ITutorialService Tutorial => _game.Tutorial;

        [Test]
        public void ANewGame_HasDoneNothing()
        {
            Assert.That(Tutorial.IsChapterDone("cook"), Is.False);
            Assert.That(Tutorial.IsRevealed("shop"), Is.False);
        }

        [Test]
        public void Progress_SurvivesASave()
        {
            Tutorial.MarkChapterDone("cook");
            Tutorial.Reveal("shop");
            SaveData save = _game.Saves.Capture();

            ServiceLocator.Clear();
            var reopened = new DomainHarness();
            reopened.Saves.Restore(save);

            Assert.That(reopened.Tutorial.IsChapterDone("cook"), Is.True);
            Assert.That(reopened.Tutorial.IsChapterDone("merge"), Is.False);
            Assert.That(reopened.Tutorial.IsRevealed("shop"), Is.True);
            Assert.That(reopened.Tutorial.IsRevealed("edit"), Is.False);
        }

        [Test]
        public void AGameSavedBeforeTheTutorial_HasNothingToLearn()
        {
            SaveData save = _game.Saves.Capture();
            save.Version = SaveData.FirstVersionWithTutorial - 1;

            ServiceLocator.Clear();
            var reopened = new DomainHarness();
            reopened.Saves.Restore(save);

            Assert.That(reopened.Tutorial.IsChapterDone("cook"), Is.True);
            Assert.That(reopened.Tutorial.IsRevealed("shop"), Is.True);

            // And it stays that way through the next save, which is a current one.
            SaveData next = reopened.Saves.Capture();
            ServiceLocator.Clear();
            var again = new DomainHarness();
            again.Saves.Restore(next);
            Assert.That(again.Tutorial.IsChapterDone("decorate"), Is.True);
        }

        [Test]
        public void AMissingProgress_IsRefused()
        {
            SaveData save = _game.Saves.Capture();
            save.Tutorial = null;

            ServiceLocator.Clear();
            var reopened = new DomainHarness();

            Assert.That(() => reopened.Saves.Restore(save), Throws.TypeOf<SaveDataException>().With.Message.Contains("tutorial"));
        }

        [Test]
        public void AnEmptyChapterName_IsRefused()
        {
            SaveData save = _game.Saves.Capture();
            save.Tutorial.Chapters = new[] { "cook", "" };

            ServiceLocator.Clear();
            var reopened = new DomainHarness();

            Assert.That(() => reopened.Saves.Restore(save), Throws.TypeOf<SaveDataException>().With.Message.Contains("chapter"));
        }

        [Test]
        public void AnEmptyId_CantBeMarked()
        {
            Assert.That(() => Tutorial.MarkChapterDone(""), Throws.ArgumentException);
            Assert.That(() => Tutorial.Reveal(null), Throws.ArgumentException);
        }

        [Test]
        public void TwoDishesThatMerge_AreFound()
        {
            Assert.That(Tutorial.TryGetMergePair(out _, out _), Is.False);

            Cook();

            Assert.That(Tutorial.TryGetMergePair(out int from, out int into), Is.True);
            Assert.That(_game.ItemAt(from), Is.EqualTo(_game.ItemAt(into)));
            Assert.That(_game.Board.Drop(from, DropTarget.OnCell(into)), Is.EqualTo(DropOutcome.Merged));
            Assert.That(Tutorial.TryGetMergePair(out _, out _), Is.False, "the board changed, so the pair is looked for again");
        }

        [Test]
        public void TheFirstOrder_IsServableOnceItsDishIsCooked()
        {
            Cook();
            Merge();
            Assert.That(Tutorial.TryGetServableTable(out _), Is.False, "nobody has ordered yet");

            BringTheFirstCustomer();

            Assert.That(Tutorial.TryGetServableTable(out int table), Is.True, "the scripted first order is the first merge");
            Assert.That(table, Is.Zero);
        }

        [Test]
        public void AnUpgrade_IsOfferedOnlyWithTheCoinsForTheCheapest()
        {
            _game.Wallet.TrySpend(_game.Wallet.Coins);
            _game.Wallet.Add(CapacityLevel2Cost - 1);
            Assert.That(Tutorial.TryGetAffordableUpgrade(SushiStation, out _), Is.False);

            _game.Wallet.Add(1);

            Assert.That(Tutorial.TryGetAffordableUpgrade(SushiStation, out UpgradeKind kind), Is.True);
            Assert.That(kind, Is.EqualTo(UpgradeKind.Capacity));
        }

        [Test]
        public void ALockedStation_OffersNoUpgrade()
        {
            _game.Wallet.Add(10000);

            Assert.That(_game.Stations.IsUnlocked(SpecCatalogue.NoodleStation), Is.False);
            Assert.That(Tutorial.TryGetAffordableUpgrade(SpecCatalogue.NoodleStation, out _), Is.False);
        }

        [Test]
        public void ADecoration_IsTheCheapestOne_NeverATable()
        {
            _game.Wallet.TrySpend(_game.Wallet.Coins);
            _game.Wallet.Add(BambooPrice - 1);
            Assert.That(Tutorial.TryGetAffordableDecoration(out _), Is.False);

            _game.Wallet.Add(SpecCatalogue.TablePrice);

            Assert.That(Tutorial.TryGetAffordableDecoration(out int furniture), Is.True);
            Assert.That(furniture, Is.EqualTo(SpecCatalogue.Bamboo));
        }

        [Test]
        public void AskingEveryFrame_AllocatesNothing()
        {
            Cook();
            Tutorial.MarkChapterDone("cook");

            NoAllocation.Assert(() =>
            {
                Tutorial.IsChapterDone("cook");
                Tutorial.IsRevealed("shop");
                Tutorial.TryGetMergePair(out _, out _);
                Tutorial.TryGetServableTable(out _);
                Tutorial.TryGetAffordableUpgrade(SushiStation, out _);
                Tutorial.TryGetAffordableDecoration(out _);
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
