using System;
using System.Collections.Generic;

namespace SushiPanic.Domain.Floor
{
    public sealed class FloorService : IFloorService
    {
        private readonly PathFinder _pathFinder;

        public FloorService(FloorPlan plan)
        {
            Plan = plan ?? throw new ArgumentNullException(nameof(plan));
            _pathFinder = new PathFinder(plan.CreateGrid());
        }

        public IReadOnlyList<Type> Dependencies => Array.Empty<Type>();

        public FloorPlan Plan { get; }

        public void Initialize()
        {
        }

        public bool TryFindPath(FloorCell from, FloorCell to, List<FloorCell> path) => _pathFinder.TryFindPath(from, to, path);

        public void Dispose()
        {
        }
    }
}
