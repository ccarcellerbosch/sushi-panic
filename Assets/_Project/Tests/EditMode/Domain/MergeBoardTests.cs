using System;
using NUnit.Framework;
using SushiPanic.Domain.Board;

namespace SushiPanic.Tests.EditMode.Domain
{
    public sealed class MergeBoardTests
    {
        private static readonly Item Salmon = new Item(0, 1);
        private static readonly Item Noodles = new Item(1, 1);

        private MergeBoard _board;

        [SetUp]
        public void SetUp() => _board = new MergeBoard(6, 6);

        [Test]
        public void ClosestEmptyCell_IsTheOneNearestThePoint()
        {
            // The sushi output sits just behind the back row, above column 1: cell (1, 5) = 31.
            Assert.That(_board.TryFindClosestEmptyCell(new BoardPoint(1f, 6f), out int cell), Is.True);
            Assert.That(cell, Is.EqualTo(31));
        }

        [Test]
        public void ClosestEmptyCell_TiesGoToTheLowestIndex()
        {
            // (2.5, -1) is as far from cell 2 as from cell 3.
            _board.TryFindClosestEmptyCell(new BoardPoint(2.5f, -1f), out int cell);

            Assert.That(cell, Is.EqualTo(2));
        }

        [Test]
        public void ClosestEmptyCell_SkipsOccupiedCells()
        {
            _board.Place(31, Salmon);

            _board.TryFindClosestEmptyCell(new BoardPoint(1f, 6f), out int cell);

            Assert.That(cell, Is.EqualTo(30), "Cells 30 and 32 tie; the lower index wins.");
        }

        [Test]
        public void ClosestEmptyCell_OnAFullBoard_FindsNothing()
        {
            for (int cell = 0; cell < _board.CellCount; cell++)
            {
                _board.Place(cell, Salmon);
            }

            Assert.That(_board.TryFindClosestEmptyCell(new BoardPoint(1f, 6f), out _), Is.False);
            Assert.That(_board.EmptyCellCount, Is.Zero);
        }

        [Test]
        public void EmptyCellCount_FollowsPlaceAndRemove()
        {
            _board.Place(0, Salmon);
            _board.Place(1, Noodles);
            _board.Remove(0);

            Assert.That(_board.EmptyCellCount, Is.EqualTo(35));
        }

        [Test]
        public void MoveOntoAnOccupiedCell_Throws_AndKeepsBothItems()
        {
            _board.Place(0, Salmon);
            _board.Place(1, Noodles);

            Assert.That(() => _board.Move(0, 1), Throws.InvalidOperationException);
            Assert.That(_board.TryGetItem(0, out Item first) && first == Salmon, Is.True);
            Assert.That(_board.TryGetItem(1, out Item second) && second == Noodles, Is.True);
        }

        [Test]
        public void CellsOutsideTheBoard_Throw()
        {
            Assert.That(() => _board.TryGetItem(36, out _), Throws.InstanceOf<ArgumentOutOfRangeException>());
        }
    }
}
