using System.Collections.Generic;
using NUnit.Framework;
using SushiPanic.Domain.Floor;

namespace SushiPanic.Tests.EditMode.Domain
{
    /// <summary>The plan's own shape. Where furniture may stand is the floor service's job: see FloorServiceTests.</summary>
    public sealed class FloorPlanTests
    {
        [Test]
        public void SpecFloor_IsValid()
        {
            Assert.That(Problems(SpecCatalogue.Floor()), Is.Empty);
        }

        [Test]
        public void AFloorSmallerThanTwoByTwo_IsReported()
        {
            var plan = new FloorPlan(1, 6, new FloorCell(0, 0), new FloorRect[0], new FloorRect[0], new FurniturePlacement[0]);

            Assert.That(Problems(plan), Has.Some.Contains("2 x 2"));
        }

        [Test]
        public void AnEntranceOffTheFloor_IsReported()
        {
            var plan = new FloorPlan(6, 6, new FloorCell(6, 0), new FloorRect[0], new FloorRect[0], new FurniturePlacement[0]);

            Assert.That(Problems(plan), Has.Some.Contains("entrance"));
        }

        [Test]
        public void AnObstacleOrAReservedAreaOffTheFloor_IsReported()
        {
            var plan = new FloorPlan(6, 6, new FloorCell(0, 0),
                new[] { new FloorRect(5, 5, 2, 1) },
                new[] { new FloorRect(0, 5, 1, 2) },
                new FurniturePlacement[0]);

            Assert.That(Problems(plan), Has.Exactly(2).Contains("off the floor"));
        }

        private static List<string> Problems(FloorPlan plan)
        {
            var problems = new List<string>();
            plan.Validate(problems);
            return problems;
        }
    }
}
