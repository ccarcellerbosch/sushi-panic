using System;
using System.Linq;
using NUnit.Framework;
using SushiPanic.Domain.Board;
using SushiPanic.Domain.Catalogue;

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

        private static GameCatalogue Catalogue(
            ChainDefinition[] chains = null, StationDefinition[] stations = null, UpgradeTable upgrades = null)
        {
            GameCatalogue spec = SpecCatalogue.Create();
            return new GameCatalogue(
                spec.BoardColumns,
                spec.BoardRows,
                chains ?? spec.Chains.ToArray(),
                stations ?? new[] { new StationDefinition("sushi", 0, 0, new BoardPoint(1f, 6f)) },
                spec.SpawnTable,
                upgrades ?? spec.Upgrades);
        }
    }
}
