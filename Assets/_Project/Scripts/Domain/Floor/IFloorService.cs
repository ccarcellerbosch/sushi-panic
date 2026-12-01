using System.Collections.Generic;
using SushiPanic.Domain.Services;

namespace SushiPanic.Domain.Floor
{
    /// <summary>The restaurant floor: its plan, and paths across it for the customers (spec §9).</summary>
    public interface IFloorService : IService
    {
        FloorPlan Plan { get; }

        /// <summary>
        /// Writes the shortest walkable path into <paramref name="path"/>, both ends included, reusing the list.
        /// False, with an empty list, when there is none.
        /// </summary>
        bool TryFindPath(FloorCell from, FloorCell to, List<FloorCell> path);
    }
}
