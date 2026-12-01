using System;
using System.Collections.Generic;

namespace SushiPanic.Domain.Floor
{
    /// <summary>
    /// A* on the <see cref="FloorGrid"/>, moving between side neighbours with a Manhattan heuristic. Every buffer is
    /// allocated once for the grid size, and a search stamp replaces clearing them, so a search allocates nothing.
    /// </summary>
    public sealed class PathFinder
    {
        private static readonly int[] StepX = { 1, -1, 0, 0 };
        private static readonly int[] StepY = { 0, 0, 1, -1 };

        private readonly FloorGrid _grid;
        private readonly int[] _cost;
        private readonly int[] _cameFrom;
        private readonly int[] _openStamp;
        private readonly int[] _closedStamp;
        private readonly MinHeap _open;
        private int _stamp;

        public PathFinder(FloorGrid grid)
        {
            _grid = grid ?? throw new ArgumentNullException(nameof(grid));
            int cells = grid.CellCount;
            _cost = new int[cells];
            _cameFrom = new int[cells];
            _openStamp = new int[cells];
            _closedStamp = new int[cells];

            // A cell is pushed again each time a cheaper way to it is found, at most once per side, plus the start.
            _open = new MinHeap(cells * StepX.Length + 1);
        }

        /// <summary>
        /// Writes the shortest walkable path into <paramref name="path"/>, both ends included. False, with an empty
        /// path, when either end is blocked or no path joins them.
        /// </summary>
        public bool TryFindPath(FloorCell from, FloorCell to, List<FloorCell> path)
        {
            if (path == null)
            {
                throw new ArgumentNullException(nameof(path));
            }

            path.Clear();
            if (!_grid.IsWalkable(from) || !_grid.IsWalkable(to))
            {
                return false;
            }

            int start = _grid.IndexOf(from);
            int goal = _grid.IndexOf(to);
            NextStamp();
            _open.Clear();
            Open(start, cost: 0, cameFrom: -1, to);

            while (_open.Count > 0)
            {
                int current = _open.Pop();
                if (_closedStamp[current] == _stamp)
                {
                    continue;
                }

                if (current == goal)
                {
                    WritePath(goal, path);
                    return true;
                }

                _closedStamp[current] = _stamp;
                FloorCell cell = _grid.CellAt(current);
                for (int side = 0; side < StepX.Length; side++)
                {
                    var next = new FloorCell(cell.X + StepX[side], cell.Y + StepY[side]);
                    if (!_grid.IsWalkable(next))
                    {
                        continue;
                    }

                    int index = _grid.IndexOf(next);
                    int cost = _cost[current] + 1;
                    if (_closedStamp[index] != _stamp && (_openStamp[index] != _stamp || cost < _cost[index]))
                    {
                        Open(index, cost, current, to);
                    }
                }
            }

            return false;
        }

        private void Open(int index, int cost, int cameFrom, FloorCell goal)
        {
            _openStamp[index] = _stamp;
            _cost[index] = cost;
            _cameFrom[index] = cameFrom;
            FloorCell cell = _grid.CellAt(index);
            _open.Push(index, cost + Math.Abs(goal.X - cell.X) + Math.Abs(goal.Y - cell.Y));
        }

        private void WritePath(int goal, List<FloorCell> path)
        {
            for (int index = goal; index >= 0; index = _cameFrom[index])
            {
                path.Add(_grid.CellAt(index));
            }

            path.Reverse();
        }

        private void NextStamp()
        {
            _stamp++;
            if (_stamp != int.MaxValue)
            {
                return;
            }

            // After two billion searches the stamps wrap: start the bookkeeping over.
            Array.Clear(_openStamp, 0, _openStamp.Length);
            Array.Clear(_closedStamp, 0, _closedStamp.Length);
            _stamp = 1;
        }

        /// <summary>Binary min-heap of cell indices by priority, on fixed arrays.</summary>
        private sealed class MinHeap
        {
            private readonly int[] _items;
            private readonly int[] _priorities;

            public MinHeap(int capacity)
            {
                _items = new int[capacity];
                _priorities = new int[capacity];
            }

            public int Count { get; private set; }

            public void Clear() => Count = 0;

            public void Push(int item, int priority)
            {
                int child = Count++;
                while (child > 0)
                {
                    int parent = (child - 1) / 2;
                    if (_priorities[parent] <= priority)
                    {
                        break;
                    }

                    _items[child] = _items[parent];
                    _priorities[child] = _priorities[parent];
                    child = parent;
                }

                _items[child] = item;
                _priorities[child] = priority;
            }

            public int Pop()
            {
                int top = _items[0];
                int lastItem = _items[--Count];
                int lastPriority = _priorities[Count];
                int parent = 0;
                while (true)
                {
                    int child = parent * 2 + 1;
                    if (child >= Count)
                    {
                        break;
                    }

                    if (child + 1 < Count && _priorities[child + 1] < _priorities[child])
                    {
                        child++;
                    }

                    if (_priorities[child] >= lastPriority)
                    {
                        break;
                    }

                    _items[parent] = _items[child];
                    _priorities[parent] = _priorities[child];
                    parent = child;
                }

                _items[parent] = lastItem;
                _priorities[parent] = lastPriority;
                return top;
            }
        }
    }
}
