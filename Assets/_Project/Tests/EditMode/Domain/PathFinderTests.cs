using System;
using System.Collections.Generic;
using NUnit.Framework;
using SushiPanic.Domain.Floor;

namespace SushiPanic.Tests.EditMode.Domain
{
    public sealed class PathFinderTests
    {
        private FloorGrid _grid;
        private PathFinder _finder;
        private List<FloorCell> _path;
        private bool[] _blocked;

        [SetUp]
        public void SetUp()
        {
            _grid = new FloorGrid(5, 5);
            _finder = new PathFinder(_grid);
            _path = new List<FloorCell>(_grid.CellCount);
            _blocked = new bool[_grid.CellCount];
        }

        [Test]
        public void OnAnOpenFloor_ThePathIsStraight_WithBothEnds()
        {
            Assert.That(_finder.TryFindPath(Cell(0, 0), Cell(4, 0), _path), Is.True);
            Assert.That(_path, Is.EqualTo(new[] { Cell(0, 0), Cell(1, 0), Cell(2, 0), Cell(3, 0), Cell(4, 0) }));
        }

        [Test]
        public void AWall_IsWalkedAround_ByTheShortestWay()
        {
            Block(new FloorRect(2, 0, 1, 4));
            _finder = new PathFinder(_grid);

            Assert.That(_finder.TryFindPath(Cell(0, 0), Cell(4, 0), _path), Is.True);

            // Up to the gap in the top row, across, and back down: 13 cells.
            Assert.That(_path.Count, Is.EqualTo(13));
            AssertIsAWalk(_path);
        }

        [Test]
        public void AWalledInGoal_HasNoPath()
        {
            Block(new FloorRect(3, 0, 1, 5));
            _finder = new PathFinder(_grid);

            Assert.That(_finder.TryFindPath(Cell(0, 0), Cell(4, 4), _path), Is.False);
            Assert.That(_path, Is.Empty);
        }

        [Test]
        public void ABlockedOrOffFloorEnd_HasNoPath()
        {
            Block(new FloorRect(4, 4, 1, 1));
            _finder = new PathFinder(_grid);

            Assert.That(_finder.TryFindPath(Cell(0, 0), Cell(4, 4), _path), Is.False);
            Assert.That(_finder.TryFindPath(Cell(-1, 0), Cell(2, 2), _path), Is.False);
        }

        [Test]
        public void FromACellToItself_ThePathIsThatCell()
        {
            Assert.That(_finder.TryFindPath(Cell(2, 2), Cell(2, 2), _path), Is.True);
            Assert.That(_path, Is.EqualTo(new[] { Cell(2, 2) }));
        }

        [Test]
        public void TheListIsReused_NotAppendedTo()
        {
            _finder.TryFindPath(Cell(0, 0), Cell(4, 4), _path);
            _finder.TryFindPath(Cell(0, 0), Cell(1, 0), _path);

            Assert.That(_path, Is.EqualTo(new[] { Cell(0, 0), Cell(1, 0) }));
        }

        [Test]
        public void ManySearchesInARow_StayCorrect()
        {
            Block(new FloorRect(2, 1, 1, 4));
            _finder = new PathFinder(_grid);

            for (int search = 0; search < 1000; search++)
            {
                Assert.That(_finder.TryFindPath(Cell(0, 4), Cell(4, 4), _path), Is.True);
            }

            Assert.That(_path.Count, Is.EqualTo(13));
            AssertIsAWalk(_path);
        }

        [Test]
        public void Searching_AllocatesNothing()
        {
            Block(new FloorRect(2, 0, 1, 4));
            _finder = new PathFinder(_grid);

            NoAllocation.Assert(() => _finder.TryFindPath(Cell(0, 0), Cell(4, 0), _path));
        }

        private void AssertIsAWalk(IReadOnlyList<FloorCell> path)
        {
            for (int step = 0; step < path.Count; step++)
            {
                Assert.That(_grid.IsWalkable(path[step]), Is.True, $"{path[step]} is blocked.");
                if (step > 0)
                {
                    int distance = Math.Abs(path[step].X - path[step - 1].X) + Math.Abs(path[step].Y - path[step - 1].Y);
                    Assert.That(distance, Is.EqualTo(1), $"{path[step - 1]} -> {path[step]} is not one step.");
                }
            }
        }

        private static FloorCell Cell(int x, int y) => new FloorCell(x, y);

        // The grid takes a whole layout at once, as the floor service writes it.
        private void Block(FloorRect area)
        {
            for (int y = area.Y; y < area.Y + area.Height; y++)
            {
                for (int x = area.X; x < area.X + area.Width; x++)
                {
                    _blocked[_grid.IndexOf(new FloorCell(x, y))] = true;
                }
            }

            _grid.Load(_blocked);
        }
    }
}
