using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using SushiPanic.Domain.Floor;
using SushiPanic.Domain.Services;

namespace SushiPanic.Tests.EditMode.Domain
{
    /// <summary>
    /// The furniture shop and the placement rules (spec §9): no overlap, no reserved cell, and every seat still
    /// reachable from the entrance. The spec floor starts with tables at (6, 14) and (10, 14), seats one row in front
    /// and one row behind the middle of each.
    /// </summary>
    public sealed class FloorServiceTests
    {
        private const int Table = SpecCatalogue.Table;
        private const int Bamboo = SpecCatalogue.Bamboo;
        private const int Bench = SpecCatalogue.Bench;

        private DomainHarness _game;
        private List<string> _events;

        private IFloorService Floor => _game.Floor;

        [SetUp]
        public void SetUp()
        {
            ServiceLocator.Clear();
            _game = new DomainHarness();
            _events = new List<string>();
            Floor.OnFurnitureBought += furniture => _events.Add($"bought {furniture}");
            Floor.OnFurniturePlaced += placed => _events.Add($"placed {placed.Placement.Furniture} at {placed.Placement.Origin}");
            Floor.OnFurnitureMoved += placed => _events.Add($"moved {placed.Placement.Furniture} to {placed.Placement.Origin}");
            Floor.OnFurnitureStored += placed => _events.Add($"stored {placed.Placement.Furniture}");
        }

        [TearDown]
        public void TearDown() => ServiceLocator.Clear();

        [Test]
        public void ANewGame_StartsWithTwoTables_InTheFirstSlots_AndRoomForTheTwoTheShopSells()
        {
            Assert.That(Floor.TableSlotCount, Is.EqualTo(4));
            Assert.That(Floor.TryGetTable(0, out TableLayout first), Is.True);
            Assert.That(first.Seats, Is.EqualTo(new[] { Cell(7, 13), Cell(7, 16) }));
            Assert.That(Floor.TryGetTable(1, out _), Is.True);
            Assert.That(Floor.TryGetTable(2, out _), Is.False);
        }

        [Test]
        public void Buying_TakesTheCoins_AndPutsThePieceInStorage()
        {
            _game.Wallet.Add(100);

            Assert.That(Floor.Buy(Bamboo), Is.EqualTo(ShopOutcome.Bought));

            Assert.That(_game.Wallet.Coins, Is.EqualTo(60));
            Assert.That(Floor.Owned(Bamboo), Is.EqualTo(1));
            Assert.That(Floor.Bought(Bamboo), Is.EqualTo(1));
            Assert.That(_events, Is.EqualTo(new[] { $"bought {Bamboo}" }));
        }

        [Test]
        public void Buying_WithoutEnoughCoins_ChangesNothing()
        {
            _game.Wallet.Add(39);

            Assert.That(Floor.Buy(Bamboo), Is.EqualTo(ShopOutcome.NotEnoughCoins));

            Assert.That(_game.Wallet.Coins, Is.EqualTo(39));
            Assert.That(Floor.Owned(Bamboo), Is.Zero);
            Assert.That(_events, Is.Empty);
        }

        [Test]
        public void TheShop_SellsTwoTables_AndNoMore()
        {
            _game.Wallet.Add(SpecCatalogue.TablePrice * 3);

            Assert.That(Floor.Buy(Table), Is.EqualTo(ShopOutcome.Bought));
            Assert.That(Floor.Buy(Table), Is.EqualTo(ShopOutcome.Bought));
            Assert.That(Floor.Buy(Table), Is.EqualTo(ShopOutcome.SoldOut));

            Assert.That(_game.Wallet.Coins, Is.EqualTo(SpecCatalogue.TablePrice), "a sold-out piece costs nothing");
        }

        [Test]
        public void Placing_PutsAPieceFromStorageOnTheFloor_WhereCustomersWalkAroundIt()
        {
            Buy(Bamboo);
            var path = new List<FloorCell>();

            Assert.That(Floor.Place(Piece(Bamboo, 0, 18), out PlacedFurniture placed), Is.EqualTo(PlacementCheck.Allowed));

            Assert.That(placed.IsTable, Is.False);
            Assert.That(Floor.Owned(Bamboo), Is.Zero);
            Assert.That(Floor.Placed, Has.Member(placed));
            Assert.That(Floor.TryFindPath(SpecCatalogue.Entrance, Cell(0, 18), path), Is.False, "the pot blocks its cell");
            Assert.That(_events.Last(), Is.EqualTo($"placed {Bamboo} at (0, 18)"));
        }

        [Test]
        public void Placing_APieceNotInStorage_Throws()
        {
            Assert.That(() => Floor.Place(Piece(Bamboo, 0, 18), out _), Throws.InvalidOperationException);
        }

        [TestCase(13, 18, PlacementCheck.OffFloor, TestName = "Half the bench past the right wall")]
        [TestCase(7, 14, PlacementCheck.Overlaps, TestName = "On a table")]
        [TestCase(1, 5, PlacementCheck.CoversReserved, TestName = "On the kitchen side")]
        [TestCase(12, 13, PlacementCheck.CoversReserved, TestName = "In the doorway")]
        [TestCase(5, 12, PlacementCheck.CoversReserved, TestName = "In front of the stations")]
        [TestCase(6, 13, PlacementCheck.CoversReserved, TestName = "On a table's seat")]
        [TestCase(1, 18, PlacementCheck.Allowed, TestName = "Against the back wall")]
        public void APlacement_IsCheckedAgainstTheRules(int x, int y, PlacementCheck expected)
        {
            Buy(Bench);

            Assert.That(Floor.CheckPlace(Piece(Bench, x, y)), Is.EqualTo(expected));
        }

        [Test]
        public void APieceThatWouldCutOffASeat_IsRefused()
        {
            // The seat behind the first table, (7, 16), keeps one way in after two pots: the cell behind it.
            PlaceBought(Bamboo, 6, 16);
            PlaceBought(Bamboo, 8, 16);
            Buy(Bamboo);

            Assert.That(Floor.CheckPlace(Piece(Bamboo, 7, 17)), Is.EqualTo(PlacementCheck.BlocksPath));
            Assert.That(Floor.CheckPlace(Piece(Bamboo, 7, 18)), Is.EqualTo(PlacementCheck.Allowed), "the cell behind that one is fine");
        }

        [TestCase(0, 17, 0, TestName = "Its back seat past the back wall")]
        [TestCase(0, 14, 1, TestName = "Turned, a seat past the left wall")]
        public void ATableWithASeatOffTheFloor_IsRefused(int x, int y, int quarterTurns)
        {
            Buy(Table);

            Assert.That(Floor.CheckPlace(SpecCatalogue.TableAt(x, y, quarterTurns)), Is.EqualTo(PlacementCheck.BlocksPath));
        }

        [Test]
        public void ATableWithASeatUnderAnotherPiece_IsRefused()
        {
            PlaceBought(Bamboo, 2, 15);
            Buy(Table);

            Assert.That(Floor.CheckPlace(SpecCatalogue.TableAt(1, 13)), Is.EqualTo(PlacementCheck.BlocksPath), "its back seat is (2, 15)");
        }

        [Test]
        public void ABoughtTable_TakesTheNextSlot_WithItsSeatsTurnedWithIt()
        {
            Buy(Table);

            Assert.That(Floor.Place(SpecCatalogue.TableAt(1, 14, quarterTurns: 1), out PlacedFurniture table), Is.EqualTo(PlacementCheck.Allowed));

            Assert.That(table.TableSlot, Is.EqualTo(2));
            Assert.That(Floor.TryGetTable(2, out TableLayout layout), Is.True);
            Assert.That(layout.Footprint, Is.EqualTo(new FloorRect(1, 14, 2, 3)));
            Assert.That(layout.Seats, Is.EqualTo(new[] { Cell(0, 15), Cell(3, 15) }));
        }

        [Test]
        public void MovingATable_MovesItsSeats_AndIgnoresItsOwnOldPlace()
        {
            PlacedFurniture first = TableInSlot(0);

            Assert.That(Floor.Move(first.Id, SpecCatalogue.TableAt(5, 14)), Is.EqualTo(PlacementCheck.Allowed));

            Assert.That(Floor.TryGetTable(0, out TableLayout layout), Is.True);
            Assert.That(layout.Seats, Is.EqualTo(new[] { Cell(6, 13), Cell(6, 16) }));
            Assert.That(_events, Is.EqualTo(new[] { $"moved {Table} to (5, 14)" }));
        }

        [Test]
        public void ARefusedMove_LeavesThePieceWhereItWas()
        {
            PlacedFurniture first = TableInSlot(0);

            Assert.That(Floor.Move(first.Id, SpecCatalogue.TableAt(9, 14)), Is.EqualTo(PlacementCheck.Overlaps));

            Assert.That(first.Placement.Origin, Is.EqualTo(Cell(6, 14)));
            Assert.That(_events, Is.Empty);
        }

        [Test]
        public void StoringADecoration_PutsItBackInStorage_AndFreesItsCell()
        {
            PlacedFurniture pot = PlaceBought(Bamboo, 0, 18);
            var path = new List<FloorCell>();

            Assert.That(Floor.Store(pot.Id), Is.EqualTo(PlacementCheck.Allowed));

            Assert.That(Floor.Owned(Bamboo), Is.EqualTo(1));
            Assert.That(Floor.Placed, Has.No.Member(pot));
            Assert.That(Floor.TryFindPath(SpecCatalogue.Entrance, Cell(0, 18), path), Is.True);
            Assert.That(_events.Last(), Is.EqualTo($"stored {Bamboo}"));
        }

        [Test]
        public void TheLastTable_CantBeStored()
        {
            Assert.That(Floor.Store(TableInSlot(0).Id), Is.EqualTo(PlacementCheck.Allowed));
            Assert.That(Floor.TryGetTable(0, out _), Is.False);

            Assert.That(Floor.Store(TableInSlot(1).Id), Is.EqualTo(PlacementCheck.LastTable));
        }

        [Test]
        public void AStoredTablesSlot_GoesToTheNextTablePlaced()
        {
            Floor.Store(TableInSlot(0).Id);

            Assert.That(Floor.Place(SpecCatalogue.TableAt(1, 16), out PlacedFurniture table), Is.EqualTo(PlacementCheck.Allowed));

            Assert.That(table.TableSlot, Is.Zero);
        }

        [Test]
        public void ATableWithCustomers_CantBeMovedOrStored_ButTheOthersCan()
        {
            _game.Clock.AdvanceSeconds(SpecCatalogue.ArrivalDelay.TotalSeconds);
            _game.Orders.Tick();
            PlacedFurniture busy = TableInSlot(0);

            Assert.That(Floor.CheckMove(busy.Id, SpecCatalogue.TableAt(5, 14)), Is.EqualTo(PlacementCheck.TableInUse));
            Assert.That(Floor.Move(busy.Id, SpecCatalogue.TableAt(5, 14)), Is.EqualTo(PlacementCheck.TableInUse));
            Assert.That(Floor.Store(busy.Id), Is.EqualTo(PlacementCheck.TableInUse));
            Assert.That(Floor.Move(TableInSlot(1).Id, SpecCatalogue.TableAt(10, 15)), Is.EqualTo(PlacementCheck.Allowed));
        }

        [Test]
        public void AFreeSpot_IsTheNearestAllowedOne()
        {
            Buy(Bench);

            // Asked for the first table's middle: the table and its seats are taken, so the bench goes beside the
            // front seat, the first of the two nearest spots.
            Assert.That(Floor.TryFindSpot(Bench, Cell(7, 14), out FurniturePlacement spot), Is.True);

            Assert.That(spot.Origin, Is.EqualTo(Cell(5, 13)));
            Assert.That(Floor.CheckPlace(spot), Is.EqualTo(PlacementCheck.Allowed));
        }

        [Test]
        public void AFloorWithNoRoomForAPiece_HasNoSpotForIt()
        {
            // Two cells: the entrance, which stays clear, and one more. A pot fits; a bench never does.
            var floor = new FloorService(new FloorPlan(2, 1, Cell(0, 0), new FloorRect[0], new FloorRect[0], new FurniturePlacement[0]),
                SpecCatalogue.Furniture());

            Assert.That(floor.TryFindSpot(Bamboo, Cell(0, 0), out FurniturePlacement spot), Is.True);
            Assert.That(spot.Origin, Is.EqualTo(Cell(1, 0)));
            Assert.That(floor.TryFindSpot(Bench, Cell(0, 0), out _), Is.False);
        }

        [Test]
        public void CheckingAMove_AllocatesNothing_SoItCanRunOnEveryFingerMove()
        {
            PlacedFurniture first = TableInSlot(0);
            FurniturePlacement candidate = SpecCatalogue.TableAt(1, 16);

            NoAllocation.Assert(() => Floor.CheckMove(first.Id, candidate));
        }

        private void Buy(int furniture)
        {
            _game.Wallet.Add(Floor.Furniture[furniture].Price);
            Assert.That(Floor.Buy(furniture), Is.EqualTo(ShopOutcome.Bought));
            _events.Clear();
        }

        private PlacedFurniture PlaceBought(int furniture, int x, int y)
        {
            Buy(furniture);
            Assert.That(Floor.Place(Piece(furniture, x, y), out PlacedFurniture placed), Is.EqualTo(PlacementCheck.Allowed));
            _events.Clear();
            return placed;
        }

        private PlacedFurniture TableInSlot(int slot) => Floor.Placed.Single(placed => placed.TableSlot == slot);

        private static FurniturePlacement Piece(int furniture, int x, int y) => new FurniturePlacement(furniture, Cell(x, y), 0);

        private static FloorCell Cell(int x, int y) => new FloorCell(x, y);
    }
}
