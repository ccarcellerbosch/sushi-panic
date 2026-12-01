using System;
using System.Linq;
using NUnit.Framework;
using SushiPanic.Domain.Board;
using SushiPanic.Domain.Catalogue;
using SushiPanic.Domain.Floor;
using SushiPanic.Domain.Orders;

namespace SushiPanic.Tests.EditMode.Domain
{
    public sealed class GameCatalogueTests
    {
        [Test]
        public void SpecCatalogue_IsValid()
        {
            Assert.That(SpecCatalogue.Create().Validate(), Is.Empty);
        }

        [Test]
        public void Validate_ReportsGatesOutOfOrder()
        {
            var chain = new ChainDefinition("sushi", 15, new[] { new GateDefinition(6, 400, "tuna"), new GateDefinition(3, 60, "nori") });

            Assert.That(Catalogue(chains: new[] { chain }).Validate(), Has.Some.Contains("gate at level 3"));
        }

        [Test]
        public void Validate_ReportsAStationPointingToAMissingChain()
        {
            var station = new StationDefinition("tempura", 5, 0, new BoardPoint(0f, 6f));

            Assert.That(Catalogue(stations: new[] { station }).Validate(), Has.Some.Contains("'tempura' points to a chain that does not exist"));
        }

        [Test]
        public void Validate_ReportsDuplicateIds()
        {
            ChainDefinition sushi = SpecCatalogue.Chain("sushi", "nori", "tuna", "unagi", "ikura");

            Assert.That(Catalogue(chains: new[] { sushi, sushi }).Validate(), Has.Some.Contains("share the id 'sushi'"));
        }

        [Test]
        public void Validate_ReportsUpgradeCostsOfTheWrongLength()
        {
            var upgrades = new UpgradeTable(
                new[] { 4000, 3400 }.Select(ms => TimeSpan.FromMilliseconds(ms)),
                new[] { 15, 20 },
                new[] { 0, 10 },
                new[] { 40, 90 },
                new[] { 30 },
                new[] { 60 },
                new[] { 100 });

            Assert.That(Catalogue(upgrades: upgrades).Validate(), Has.Some.Contains("Speed upgrades need one cost per level"));
        }

        [Test]
        public void AFirstOrderBehindAGate_IsReported()
        {
            OrderTable orders = new OrderTable(SpecCatalogue.ArrivalDelay, new[] { 40, 45, 15 }, 2, 5, 25, 120, new Item(SpecCatalogue.Sushi, 3), SpecCatalogue.Vip());

            Assert.That(Catalogue(orders: orders).Validate(), Has.Some.Contains("first order asks for a dish behind a gate"));
        }

        [Test]
        public void AGateAtTheLowestOrderLevel_IsReported()
        {
            OrderTable orders = new OrderTable(SpecCatalogue.ArrivalDelay, new[] { 40, 45, 15 }, 3, 5, 25, 120, new Item(SpecCatalogue.Sushi, 3), SpecCatalogue.Vip());

            Assert.That(Catalogue(orders: orders).Validate(), Has.Some.Contains("first gate at or below the lowest order level"));
        }

        [Test]
        public void OrderLevelChancesThatDontAddUpTo100_AreReported()
        {
            OrderTable orders = new OrderTable(SpecCatalogue.ArrivalDelay, new[] { 40, 45, 10 }, 2, 5, 25, 120, new Item(SpecCatalogue.Sushi, 2), SpecCatalogue.Vip());

            Assert.That(Catalogue(orders: orders).Validate(), Has.Some.Contains("add up to 100"));
        }

        [Test]
        public void ATableWithOneSeat_IsReported_BecauseAnOrderCanBringTwoCustomers()
        {
            FloorPlan spec = SpecCatalogue.Floor();
            var oneSeat = new FloorPlan(spec.Columns, spec.Rows, spec.Entrance, spec.Obstacles,
                new[] { new TableDefinition(spec.Tables[0].Footprint, new[] { spec.Tables[0].Seats[0] }) });

            Assert.That(SpecCatalogue.Create(oneSeat).Validate(), Has.Some.Contains("needs 2 seats"));
        }

        private static GameCatalogue Catalogue(
            ChainDefinition[] chains = null, StationDefinition[] stations = null, UpgradeTable upgrades = null, OrderTable orders = null)
        {
            GameCatalogue spec = SpecCatalogue.Create();
            return new GameCatalogue(
                spec.BoardColumns,
                spec.BoardRows,
                chains ?? spec.Chains.ToArray(),
                stations ?? new[] { new StationDefinition("sushi", 0, 0, new BoardPoint(1f, 6f)) },
                spec.SpawnTable,
                upgrades ?? spec.Upgrades,
                spec.Floor,
                orders ?? spec.Orders);
        }
    }
}
