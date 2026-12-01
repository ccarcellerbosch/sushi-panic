using System;
using System.Collections.Generic;
using System.Linq;

namespace SushiPanic.Domain.Floor
{
    /// <summary>
    /// The restaurant floor as authored (spec §9): grid size, the entrance, fixed furniture customers walk around
    /// (board, stations, sell bin), cells nothing may cover, and the furniture a new game starts with.
    /// </summary>
    public sealed class FloorPlan
    {
        private readonly FloorRect[] _obstacles;
        private readonly FloorRect[] _reserved;
        private readonly FurniturePlacement[] _startingLayout;

        public FloorPlan(int columns, int rows, FloorCell entrance, IEnumerable<FloorRect> obstacles, IEnumerable<FloorRect> reserved,
            IEnumerable<FurniturePlacement> startingLayout)
        {
            Columns = columns;
            Rows = rows;
            Entrance = entrance;
            _obstacles = obstacles?.ToArray() ?? throw new ArgumentNullException(nameof(obstacles));
            _reserved = reserved?.ToArray() ?? throw new ArgumentNullException(nameof(reserved));
            _startingLayout = startingLayout?.ToArray() ?? throw new ArgumentNullException(nameof(startingLayout));
        }

        public int Columns { get; }
        public int Rows { get; }

        /// <summary>Where customers come in and go out. Always reserved.</summary>
        public FloorCell Entrance { get; }

        /// <summary>Fixed furniture: blocked for walking and placing.</summary>
        public IReadOnlyList<FloorRect> Obstacles => _obstacles;

        /// <summary>Walkable cells no furniture may cover, such as the doorway and the station fronts.</summary>
        public IReadOnlyList<FloorRect> Reserved => _reserved;

        public IReadOnlyList<FurniturePlacement> StartingLayout => _startingLayout;

        /// <summary>
        /// Checks the plan's own shape. Whether the starting furniture fits is checked with the furniture catalogue,
        /// by <see cref="Catalogue.GameCatalogue.Validate"/>.
        /// </summary>
        public void Validate(ICollection<string> problems)
        {
            if (Columns < 2 || Rows < 2)
            {
                problems.Add("The floor needs at least 2 x 2 cells.");
                return;
            }

            if (Entrance.X < 0 || Entrance.X >= Columns || Entrance.Y < 0 || Entrance.Y >= Rows)
            {
                problems.Add($"The entrance {Entrance} is off the floor.");
            }

            foreach (FloorRect area in _obstacles.Concat(_reserved))
            {
                if (!area.IsInside(Columns, Rows))
                {
                    problems.Add($"An obstacle or reserved area at {new FloorCell(area.X, area.Y)} is off the floor.");
                }
            }
        }
    }
}
