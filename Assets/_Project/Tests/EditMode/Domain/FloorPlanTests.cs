using System.Collections.Generic;
using NUnit.Framework;
using SushiPanic.Domain.Floor;

namespace SushiPanic.Tests.EditMode.Domain
{
    public sealed class FloorPlanTests
    {
        [Test]
        public void SpecFloor_IsValid_AndEverySeatIsReachable()
        {
            FloorPlan plan = SpecCatalogue.Floor();
            var problems = new List<string>();

            plan.Validate(problems);

            Assert.That(problems, Is.Empty);
            Assert.That(plan.Tables.Count, Is.EqualTo(2));
            Assert.That(plan.Tables[0].Seats.Count, Is.EqualTo(2), "a seat in front and one behind");
        }

        [Test]
        public void TheGrid_BlocksObstaclesAndTables_ButNotSeats()
        {
            FloorPlan plan = SpecCatalogue.Floor();
            FloorGrid grid = plan.CreateGrid();

            Assert.That(grid.IsWalkable(new FloorCell(5, 4)), Is.False, "board counter");
            Assert.That(grid.IsWalkable(new FloorCell(7, 15)), Is.False, "table");
            Assert.That(grid.IsWalkable(plan.Tables[0].Seats[0]), Is.True);
            Assert.That(grid.IsWalkable(plan.Entrance), Is.True);
        }

        [Test]
        public void ASeatBoxedIn_IsReported()
        {
            var plan = new FloorPlan(6, 6, new FloorCell(0, 0),
                new[] { new FloorRect(3, 3, 3, 1), new FloorRect(3, 4, 1, 2) },
                new[] { new TableDefinition(new FloorRect(5, 5, 1, 1), new[] { new FloorCell(4, 4) }) });

            Assert.That(Problems(plan), Has.Some.Contains("can't be reached"));
        }

        [Test]
        public void ABlockedEntrance_IsReported()
        {
            var plan = new FloorPlan(6, 6, new FloorCell(0, 0),
                new[] { new FloorRect(0, 0, 1, 1) },
                new[] { new TableDefinition(new FloorRect(4, 4, 1, 1), new[] { new FloorCell(3, 4) }) });

            Assert.That(Problems(plan), Has.Some.Contains("entrance"));
        }

        [Test]
        public void FurnitureOffTheFloor_IsReported()
        {
            var plan = new FloorPlan(6, 6, new FloorCell(0, 0),
                new[] { new FloorRect(5, 5, 2, 1) },
                new[] { new TableDefinition(new FloorRect(2, 2, 1, 1), new[] { new FloorCell(1, 2) }) });

            Assert.That(Problems(plan), Has.Some.Contains("off the floor"));
        }

        [Test]
        public void EverySeat_MustBeReachable_NotOnlyTheFirst()
        {
            var plan = new FloorPlan(6, 6, new FloorCell(0, 0),
                new[] { new FloorRect(3, 3, 3, 1), new FloorRect(3, 4, 1, 2) },
                new[] { new TableDefinition(new FloorRect(5, 5, 1, 1), new[] { new FloorCell(2, 2), new FloorCell(4, 4) }) });

            Assert.That(Problems(plan), Has.Exactly(1).Contains("can't be reached"));
        }

        [Test]
        public void ATableWithoutSeats_OrWithTwoSeatsOnOneCell_IsReported()
        {
            var plan = new FloorPlan(6, 6, new FloorCell(0, 0), new FloorRect[0], new[]
            {
                new TableDefinition(new FloorRect(4, 4, 1, 1), new FloorCell[0]),
                new TableDefinition(new FloorRect(2, 4, 1, 1), new[] { new FloorCell(2, 3), new FloorCell(2, 3) }),
            });

            Assert.That(Problems(plan), Has.Some.Contains("no seats").And.Some.Contains("same cell"));
        }

        [Test]
        public void AFloorWithoutTables_IsReported()
        {
            var plan = new FloorPlan(6, 6, new FloorCell(0, 0), new FloorRect[0], new TableDefinition[0]);

            Assert.That(Problems(plan), Has.Some.Contains("no tables"));
        }

        private static List<string> Problems(FloorPlan plan)
        {
            var problems = new List<string>();
            plan.Validate(problems);
            return problems;
        }
    }
}
