using System;
using System.Linq;
using SushiPanic.Domain.Board;
using SushiPanic.Domain.Catalogue;

namespace SushiPanic.Tests.EditMode.Domain
{
    /// <summary>The numbers of the slice spec (§4–§6), built in code so the rules tests don't depend on an asset.</summary>
    internal static class SpecCatalogue
    {
        public const int Sushi = 0;
        public const int Noodle = 1;
        public const int SushiStation = 0;
        public const int NoodleStation = 1;
        public const int LevelCount = 15;

        public static readonly BoardPoint SushiOutput = new BoardPoint(1f, 6f);

        public static GameCatalogue Create() => new GameCatalogue(
            6,
            6,
            new[]
            {
                Chain("sushi", "nori", "tuna", "unagi", "ikura"),
                Chain("noodle", "dashi", "ramen_egg", "chashu", "shrimp"),
            },
            new[]
            {
                new StationDefinition("sushi", Sushi, 0, SushiOutput),
                new StationDefinition("noodle", Noodle, 150, new BoardPoint(4f, 6f)),
            },
            SpawnTable(),
            Upgrades());

        public static SpawnTable SpawnTable() => new SpawnTable(new[]
        {
            new[] { 85, 15, 0, 0, 0 },
            new[] { 70, 25, 5, 0, 0 },
            new[] { 55, 32, 10, 3, 0 },
            new[] { 42, 35, 15, 6, 2 },
            new[] { 30, 38, 20, 9, 3 },
        });

        public static UpgradeTable Upgrades() => new UpgradeTable(
            new[] { 4000, 3400, 2900, 2500, 2100 }.Select(milliseconds => TimeSpan.FromMilliseconds(milliseconds)),
            new[] { 15, 20, 25, 30, 40 },
            new[] { 0, 10, 20, 30, 40 },
            new[] { 40, 90, 200, 450 },
            new[] { 30, 70, 160, 360 },
            new[] { 60, 140, 320, 700 },
            new[] { 100, 250, 600, 1400 });

        public static ChainDefinition Chain(string id, params string[] ingredients)
        {
            int[] levels = { 3, 6, 9, 12 };
            int[] costs = { 60, 400, 2500, 15000 };
            return new ChainDefinition(
                id, LevelCount, ingredients.Select((ingredient, index) => new GateDefinition(levels[index], costs[index], ingredient)));
        }
    }
}
