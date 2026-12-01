using System;
using System.Linq;
using SushiPanic.Domain.Board;
using SushiPanic.Domain.Catalogue;
using SushiPanic.Domain.Floor;
using SushiPanic.Domain.Orders;

namespace SushiPanic.Tests.EditMode.Domain
{
    /// <summary>The numbers of the slice spec (§4–§9), built in code so the rules tests don't depend on an asset.</summary>
    internal static class SpecCatalogue
    {
        public const int Sushi = 0;
        public const int Noodle = 1;
        public const int SushiStation = 0;
        public const int NoodleStation = 1;
        public const int LevelCount = 15;

        public static readonly BoardPoint SushiOutput = new BoardPoint(1f, 6f);
        public static readonly FloorCell Entrance = new FloorCell(13, 12);
        public static readonly TimeSpan ArrivalDelay = TimeSpan.FromSeconds(4);
        public static readonly TimeSpan VipPatience = TimeSpan.FromSeconds(45);

        /// <param name="floor">Replaces the spec floor, e.g. with a single table.</param>
        /// <param name="orders">Replaces the spec order numbers.</param>
        public static GameCatalogue Create(FloorPlan floor = null, OrderTable orders = null) => new GameCatalogue(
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
            Upgrades(),
            floor ?? Floor(),
            orders ?? Orders());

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

        public static FloorPlan Floor() => new FloorPlan(
            14,
            19,
            Entrance,
            new[] { new FloorRect(3, 0, 8, 9), new FloorRect(4, 8, 6, 4), new FloorRect(11, 6, 2, 2) },
            new[]
            {
                new TableDefinition(new FloorRect(6, 14, 3, 2), new[] { new FloorCell(7, 13), new FloorCell(7, 16) }),
                new TableDefinition(new FloorRect(10, 14, 3, 2), new[] { new FloorCell(11, 13), new FloorCell(11, 16) }),
            });

        /// <summary>The spec floor with only its first table, so order tests see one group at a time.</summary>
        public static FloorPlan OneTableFloor()
        {
            FloorPlan spec = Floor();
            return new FloorPlan(spec.Columns, spec.Rows, spec.Entrance, spec.Obstacles, new[] { spec.Tables[0] });
        }

        public static OrderTable Orders(int ordersBeforePairs = 5, VipRules vip = null) => new OrderTable(
            ArrivalDelay, new[] { 40, 45, 15 }, 2, ordersBeforePairs, 25, 120, new Item(Sushi, 2), vip ?? Vip());

        public static VipRules Vip(int ordersBefore = 3, int chancePercent = 15) =>
            new VipRules(ordersBefore, chancePercent, 300, VipPatience);

        public static ChainDefinition Chain(string id, params string[] ingredients)
        {
            int[] levels = { 3, 6, 9, 12 };
            int[] costs = { 60, 400, 2500, 15000 };
            return new ChainDefinition(
                id, LevelCount, ingredients.Select((ingredient, index) => new GateDefinition(levels[index], costs[index], ingredient)));
        }
    }
}
