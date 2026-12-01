using System;
using System.Collections.Generic;
using System.Linq;

namespace SushiPanic.Domain.Floor
{
    /// <summary>
    /// The restaurant floor as authored (spec §7 and §9): grid size, the entrance, fixed obstacles (board, stations,
    /// sell bin) and the tables with their seats.
    /// </summary>
    public sealed class FloorPlan
    {
        private readonly FloorRect[] _obstacles;
        private readonly TableDefinition[] _tables;

        public FloorPlan(int columns, int rows, FloorCell entrance, IEnumerable<FloorRect> obstacles, IEnumerable<TableDefinition> tables)
        {
            Columns = columns;
            Rows = rows;
            Entrance = entrance;
            _obstacles = obstacles?.ToArray() ?? throw new ArgumentNullException(nameof(obstacles));
            _tables = tables?.ToArray() ?? throw new ArgumentNullException(nameof(tables));
        }

        public int Columns { get; }
        public int Rows { get; }

        /// <summary>Where customers come in and go out.</summary>
        public FloorCell Entrance { get; }

        public IReadOnlyList<FloorRect> Obstacles => _obstacles;
        public IReadOnlyList<TableDefinition> Tables => _tables;

        /// <summary>A grid with the obstacles and the tables blocked.</summary>
        public FloorGrid CreateGrid()
        {
            var grid = new FloorGrid(Columns, Rows);
            foreach (FloorRect obstacle in _obstacles)
            {
                grid.Block(obstacle);
            }

            foreach (TableDefinition table in _tables)
            {
                grid.Block(table.Footprint);
            }

            return grid;
        }

        public void Validate(ICollection<string> problems)
        {
            if (Columns < 2 || Rows < 2)
            {
                problems.Add("The floor needs at least 2 x 2 cells.");
                return;
            }

            if (_tables.Length == 0)
            {
                problems.Add("The floor has no tables.");
            }

            for (int table = 0; table < _tables.Length; table++)
            {
                IReadOnlyList<FloorCell> seats = _tables[table].Seats;
                if (seats.Count == 0)
                {
                    problems.Add($"Table {table} has no seats.");
                }

                if (seats.Distinct().Count() != seats.Count)
                {
                    problems.Add($"Table {table} has two seats on the same cell.");
                }
            }

            bool fitsTheFloor = true;
            foreach (FloorRect area in _obstacles.Concat(_tables.Select(table => table.Footprint)))
            {
                if (!area.IsInside(Columns, Rows))
                {
                    problems.Add($"An obstacle or table at {new FloorCell(area.X, area.Y)} is off the floor.");
                    fitsTheFloor = false;
                }
            }

            if (fitsTheFloor)
            {
                ValidatePaths(problems);
            }
        }

        // Every seat must be reachable from the entrance, or a customer would wait forever (spec §9).
        private void ValidatePaths(ICollection<string> problems)
        {
            FloorGrid grid = CreateGrid();
            if (!grid.IsWalkable(Entrance))
            {
                problems.Add($"The entrance {Entrance} is blocked or off the floor.");
                return;
            }

            var finder = new PathFinder(grid);
            var path = new List<FloorCell>();
            for (int table = 0; table < _tables.Length; table++)
            {
                foreach (FloorCell seat in _tables[table].Seats)
                {
                    if (!finder.TryFindPath(Entrance, seat, path))
                    {
                        problems.Add($"The seat of table {table} at {seat} can't be reached from the entrance.");
                    }
                }
            }
        }
    }
}
