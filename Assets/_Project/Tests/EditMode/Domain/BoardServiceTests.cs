using System;
using System.Collections.Generic;
using NUnit.Framework;
using SushiPanic.Domain.Board;
using SushiPanic.Domain.Gates;
using SushiPanic.Domain.Services;

namespace SushiPanic.Tests.EditMode.Domain
{
    public sealed class BoardServiceTests
    {
        private const int Sushi = SpecCatalogue.Sushi;
        private const int Noodle = SpecCatalogue.Noodle;
        private const int SellBinTarget = -1;
        private const int NowhereTarget = -2;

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
        public void DropOnAnEmptyCell_MovesTheItem()
        {
            var moves = new List<(int, int)>();
            _game.Board.OnItemMoved += (from, to) => moves.Add((from, to));
            _game.Place(0, Sushi, 1);

            Assert.That(_game.Board.Drop(0, DropTarget.OnCell(5)), Is.EqualTo(DropOutcome.Moved));
            Assert.That(_game.ItemAt(5), Is.EqualTo(new Item(Sushi, 1)));
            Assert.That(_game.Grid.TryGetItem(0, out _), Is.False);
            Assert.That(moves, Is.EqualTo(new[] { (0, 5) }));
        }

        [Test]
        public void DropOnAnEqualItem_MergesIntoTheTargetCell()
        {
            var merges = new List<(int, int, Item)>();
            _game.Board.OnItemsMerged += (from, into, result) => merges.Add((from, into, result));
            _game.Place(0, Sushi, 1);
            _game.Place(1, Sushi, 1);

            Assert.That(_game.Board.Drop(0, DropTarget.OnCell(1)), Is.EqualTo(DropOutcome.Merged));
            Assert.That(_game.Grid.TryGetItem(0, out _), Is.False);
            Assert.That(_game.ItemAt(1), Is.EqualTo(new Item(Sushi, 2)));
            Assert.That(merges, Is.EqualTo(new[] { (0, 1, new Item(Sushi, 2)) }));
        }

        [Test]
        public void DropOnADifferentItem_SwapsThem()
        {
            _game.Place(0, Sushi, 1);
            _game.Place(1, Noodle, 1);

            Assert.That(_game.Board.Drop(0, DropTarget.OnCell(1)), Is.EqualTo(DropOutcome.Swapped));
            Assert.That(_game.ItemAt(0), Is.EqualTo(new Item(Noodle, 1)));
            Assert.That(_game.ItemAt(1), Is.EqualTo(new Item(Sushi, 1)));
        }

        [Test]
        public void DropOnAnEqualItem_BelowAnUnboughtGate_ChangesNothing()
        {
            _game.Place(0, Sushi, 2);
            _game.Place(1, Sushi, 2);

            Assert.That(_game.Board.Drop(0, DropTarget.OnCell(1)), Is.EqualTo(DropOutcome.GateLocked));
            Assert.That(_game.ItemAt(0), Is.EqualTo(new Item(Sushi, 2)));
            Assert.That(_game.ItemAt(1), Is.EqualTo(new Item(Sushi, 2)));
        }

        [Test]
        public void BuyGateAndMerge_WithTheCoins_BuysTheIngredient_AndMerges()
        {
            _game.Place(0, Sushi, 2);
            _game.Place(1, Sushi, 2);
            _game.Wallet.Add(60);

            Assert.That(_game.Board.BuyGateAndMerge(0, 1), Is.EqualTo(GatePurchase.Bought));
            Assert.That(_game.ItemAt(1), Is.EqualTo(new Item(Sushi, 3)));
            Assert.That(_game.Gates.HighestReachableLevel(Sushi), Is.EqualTo(5));
            Assert.That(_game.Wallet.Coins, Is.EqualTo(20), "60 for Nori, then 20 back as the Salmon Maki new-dish bonus.");
        }

        [Test]
        public void BuyGateAndMerge_WithoutTheCoins_ChangesNothing()
        {
            _game.Place(0, Sushi, 2);
            _game.Place(1, Sushi, 2);
            _game.Wallet.Add(59);

            Assert.That(_game.Board.BuyGateAndMerge(0, 1), Is.EqualTo(GatePurchase.NotEnoughCoins));
            Assert.That(_game.ItemAt(0), Is.EqualTo(new Item(Sushi, 2)));
            Assert.That(_game.ItemAt(1), Is.EqualTo(new Item(Sushi, 2)));
            Assert.That(_game.Wallet.Coins, Is.EqualTo(59));
        }

        [Test]
        public void BuyGateAndMerge_WhenNoGateIsNeeded_Throws()
        {
            _game.Place(0, Sushi, 1);
            _game.Place(1, Sushi, 1);

            Assert.That(() => _game.Board.BuyGateAndMerge(0, 1), Throws.InvalidOperationException);
        }

        [Test]
        public void TwoFinalDishes_Swap()
        {
            _game.BuyAllGates(Sushi);
            _game.Place(0, Sushi, SpecCatalogue.LevelCount);
            _game.Place(1, Sushi, SpecCatalogue.LevelCount);

            Assert.That(_game.Board.Drop(0, DropTarget.OnCell(1)), Is.EqualTo(DropOutcome.Swapped));
        }

        [Test]
        public void DropInTheSellBin_SellsForTheSellValue()
        {
            var sales = new List<(int, Item, int)>();
            _game.Board.OnItemSold += (cell, item, coins) => sales.Add((cell, item, coins));
            _game.Place(0, Sushi, 4);

            Assert.That(_game.Board.Drop(0, DropTarget.SellBin), Is.EqualTo(DropOutcome.Sold));
            Assert.That(_game.Grid.TryGetItem(0, out _), Is.False);
            Assert.That(_game.Wallet.Coins, Is.EqualTo(8));
            Assert.That(sales, Is.EqualTo(new[] { (0, new Item(Sushi, 4), 8) }));
        }

        [Test]
        public void DropNowhere_OrBackOnItsOwnCell_ReturnsTheItem()
        {
            _game.Place(0, Sushi, 1);

            Assert.That(_game.Board.Drop(0, DropTarget.Nowhere), Is.EqualTo(DropOutcome.Returned));
            Assert.That(_game.Board.Drop(0, DropTarget.OnCell(0)), Is.EqualTo(DropOutcome.Returned));
            Assert.That(_game.ItemAt(0), Is.EqualTo(new Item(Sushi, 1)));
        }

        [Test]
        public void DroppingFromAnEmptyCell_Throws()
        {
            Assert.That(() => _game.Board.Drop(0, DropTarget.OnCell(1)), Throws.InstanceOf<ArgumentException>());
        }

        [Test]
        public void TheFirstTimeALevelAppears_PaysTheNewDishBonus_OnlyOnce()
        {
            var discoveries = new List<(Item, int)>();
            _game.Board.OnDishDiscovered += (item, bonus) => discoveries.Add((item, bonus));
            for (int cell = 0; cell < 4; cell++)
            {
                _game.Place(cell, Sushi, 1);
            }

            _game.Board.Drop(0, DropTarget.OnCell(1));
            _game.Board.Drop(2, DropTarget.OnCell(3));

            Assert.That(discoveries, Is.EqualTo(new[] { (new Item(Sushi, 2), 10) }));
            Assert.That(_game.Wallet.Coins, Is.EqualTo(10));
        }

        [Test]
        public void TrySpawn_UsesTheEmptyCellClosestToTheOrigin_AndCountsAsADiscovery()
        {
            var spawns = new List<(int, Item)>();
            _game.Board.OnItemSpawned += (cell, item, origin) => spawns.Add((cell, item));

            Assert.That(_game.Board.TrySpawn(new Item(Sushi, 1), SpecCatalogue.SushiOutput, out int spawnedCell), Is.True);
            Assert.That(spawnedCell, Is.EqualTo(31));
            Assert.That(spawns, Is.EqualTo(new[] { (31, new Item(Sushi, 1)) }));
            Assert.That(_game.Wallet.Coins, Is.EqualTo(5), "Salmon Sashimi is a new dish: 5 x its sell value of 1.");
        }

        [Test]
        public void TrySpawn_OnAFullBoard_Fails()
        {
            _game.FillBoard(Noodle, 1);

            Assert.That(_game.Board.TrySpawn(new Item(Sushi, 1), SpecCatalogue.SushiOutput, out _), Is.False);
        }

        [Test]
        public void UndoLastSale_WithinTheWindow_PutsTheItemBack_AndTakesTheCoinsBack()
        {
            var undone = new List<(int, Item)>();
            _game.Board.OnSaleUndone += (cell, item) => undone.Add((cell, item));
            _game.Place(0, Sushi, 4);
            _game.Board.Drop(0, DropTarget.SellBin);
            _game.Clock.AdvanceSeconds(2.9);

            Assert.That(_game.Board.TryUndoLastSale(), Is.True);
            Assert.That(_game.ItemAt(0), Is.EqualTo(new Item(Sushi, 4)));
            Assert.That(_game.Wallet.Coins, Is.Zero);
            Assert.That(undone, Is.EqualTo(new[] { (0, new Item(Sushi, 4)) }));
            Assert.That(_game.Board.TryUndoLastSale(), Is.False, "A sale can only be undone once.");
        }

        [Test]
        public void UndoLastSale_AfterTheWindow_Fails()
        {
            _game.Place(0, Sushi, 4);
            _game.Board.Drop(0, DropTarget.SellBin);
            _game.Clock.AdvanceSeconds(3.1);

            Assert.That(_game.Board.TryUndoLastSale(), Is.False);
            Assert.That(_game.Wallet.Coins, Is.EqualTo(8));
        }

        [Test]
        public void UndoLastSale_WhenTheCellWasFilled_Fails()
        {
            _game.Place(0, Sushi, 4);
            _game.Board.Drop(0, DropTarget.SellBin);
            _game.Place(0, Noodle, 1);

            Assert.That(_game.Board.TryUndoLastSale(), Is.False);
            Assert.That(_game.ItemAt(0), Is.EqualTo(new Item(Noodle, 1)));
        }

        [Test]
        public void UndoLastSale_AfterTheCoinsWereSpent_Fails()
        {
            _game.Place(0, Sushi, 4);
            _game.Board.Drop(0, DropTarget.SellBin);
            _game.Wallet.TrySpend(5);

            Assert.That(_game.Board.TryUndoLastSale(), Is.False);
            Assert.That(_game.Wallet.Coins, Is.EqualTo(3));
            Assert.That(_game.Grid.TryGetItem(0, out _), Is.False);
        }

        [TestCase(1, DropOutcome.Merged)]
        [TestCase(2, DropOutcome.Swapped)]
        [TestCase(5, DropOutcome.Moved)]
        [TestCase(0, DropOutcome.Returned)]
        [TestCase(SellBinTarget, DropOutcome.Sold)]
        [TestCase(NowhereTarget, DropOutcome.Returned)]
        public void PreviewDrop_PredictsDrop(int target, DropOutcome expected)
        {
            _game.Place(0, Sushi, 1);
            _game.Place(1, Sushi, 1);
            _game.Place(2, Noodle, 1);

            Assert.That(_game.Board.PreviewDrop(0, Target(target)), Is.EqualTo(expected));
            Assert.That(_game.Board.Drop(0, Target(target)), Is.EqualTo(expected));
        }

        [Test]
        public void PreviewDrop_PredictsTheGatePrompt()
        {
            _game.Place(0, Sushi, 2);
            _game.Place(1, Sushi, 2);

            Assert.That(_game.Board.PreviewDrop(0, DropTarget.OnCell(1)), Is.EqualTo(DropOutcome.GateLocked));
        }

        [Test]
        public void PreviewDrop_ChangesNothing()
        {
            var events = new List<string>();
            _game.Board.OnItemMoved += (from, to) => events.Add("moved");
            _game.Board.OnItemsMerged += (from, into, result) => events.Add("merged");
            _game.Board.OnItemsSwapped += (first, second) => events.Add("swapped");
            _game.Board.OnItemSold += (cell, item, coins) => events.Add("sold");
            _game.Board.OnDishDiscovered += (item, bonus) => events.Add("discovered");
            _game.Place(0, Sushi, 1);
            _game.Place(1, Sushi, 1);

            _game.Board.PreviewDrop(0, DropTarget.OnCell(1));
            _game.Board.PreviewDrop(0, DropTarget.OnCell(5));
            _game.Board.PreviewDrop(0, DropTarget.SellBin);

            Assert.That(events, Is.Empty);
            Assert.That(_game.Wallet.Coins, Is.Zero);
            Assert.That(_game.ItemAt(0), Is.EqualTo(new Item(Sushi, 1)));
            Assert.That(_game.ItemAt(1), Is.EqualTo(new Item(Sushi, 1)));
            Assert.That(_game.Grid.EmptyCellCount, Is.EqualTo(_game.Grid.CellCount - 2));
        }

        [Test]
        public void PreviewDrop_FromAnEmptyCell_Throws()
        {
            Assert.Throws<ArgumentException>(() => _game.Board.PreviewDrop(0, DropTarget.OnCell(1)));
        }

        [Test]
        public void PreviewingAndDropping_AllocateNothing()
        {
            _game.Board.OnItemMoved += IgnoreTwoCells;
            _game.Board.OnItemsMerged += IgnoreMerge;
            _game.Board.OnItemsSwapped += IgnoreTwoCells;

            NoAllocation.Assert(() =>
            {
                _game.Place(0, Sushi, 1);
                _game.Place(1, Sushi, 1);
                _game.Place(2, Noodle, 1);
                _game.Board.PreviewDrop(0, DropTarget.OnCell(1));
                _game.Board.Drop(0, DropTarget.OnCell(1));
                _game.Board.Drop(1, DropTarget.OnCell(2));
                _game.Board.Drop(2, DropTarget.OnCell(3));
                _game.Grid.Remove(1);
                _game.Grid.Remove(3);
            });
        }

        private static DropTarget Target(int target) =>
            target == SellBinTarget ? DropTarget.SellBin :
            target == NowhereTarget ? DropTarget.Nowhere :
            DropTarget.OnCell(target);

        private static void IgnoreTwoCells(int first, int second)
        {
        }

        private static void IgnoreMerge(int from, int into, Item result)
        {
        }

        [Test]
        public void TakeForOrder_RemovesTheItem_AndSaysWhereItGoes()
        {
            var served = new List<(int, Item, int, int)>();
            _game.Board.OnItemServed += (cell, item, destination) => served.Add((cell, item, destination.Table, destination.Dish));
            _game.Place(4, Sushi, 2);

            Assert.That(_game.Board.TakeForOrder(4, new ServeDestination(1, 1)), Is.EqualTo(new Item(Sushi, 2)));
            Assert.That(_game.Grid.TryGetItem(4, out _), Is.False);
            Assert.That(served, Is.EqualTo(new[] { (4, new Item(Sushi, 2), 1, 1) }));
        }

        [Test]
        public void TakeForOrder_FromAnEmptyCell_Throws()
        {
            Assert.Throws<ArgumentException>(() => _game.Board.TakeForOrder(4, new ServeDestination(0, 0)));
        }

        [Test]
        public void BestDiscoveredLevel_IsTheHighestLevelSeenInTheChain()
        {
            Assert.That(_game.Board.BestDiscoveredLevel(Sushi), Is.Zero);

            _game.Board.TrySpawn(new Item(Sushi, 3), SpecCatalogue.SushiOutput, out _);
            _game.Board.TrySpawn(new Item(Sushi, 1), SpecCatalogue.SushiOutput, out _);

            Assert.That(_game.Board.BestDiscoveredLevel(Sushi), Is.EqualTo(3));
            Assert.That(_game.Board.BestDiscoveredLevel(Noodle), Is.Zero);
        }
    }
}
