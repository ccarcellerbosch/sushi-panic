using NUnit.Framework;
using SushiPanic.Game.Board;
using UnityEngine;

namespace SushiPanic.Tests.EditMode
{
    /// <summary>A dragged item never leaves the board, and stops following a finger that has left it.</summary>
    public sealed class BoardDragConfinementTests
    {
        // A 6 × 6 board of 1 m cells; item centres stay half a cell from the edges.
        private static readonly Rect Board = new Rect(0f, 0f, 6f, 6f);
        private const float HalfCell = 0.5f;
        private const float Tolerance = 1e-4f;

        private BoardDragConfinement _drag;

        [SetUp]
        public void SetUp()
        {
            _drag = new BoardDragConfinement(Board, HalfCell);
            _drag.Begin(P(3f, 3f), P(3f, 3f));
        }

        [Test]
        public void FingerOverTheBoard_IsFollowed()
        {
            _drag.MoveFinger(P(4f, 2.5f));

            AssertItemAt(4f, 2.5f);
        }

        [Test]
        public void FingerNearTheEdge_KeepsTheWholeItemOnTheBoard()
        {
            _drag.MoveFinger(P(5.9f, 3f));

            AssertItemAt(5.5f, 3f);
        }

        [Test]
        public void FingerLeavingTheBoard_ParksTheItemAtTheEdge()
        {
            _drag.MoveFinger(P(5f, 3f));
            _drag.MoveFinger(P(9f, 3f));

            AssertItemAt(5.5f, 3f);
        }

        [Test]
        public void FingerMovingOutsideTheBoard_IsNotFollowed()
        {
            _drag.MoveFinger(P(9f, 3f));
            _drag.MoveFinger(P(9f, 0.5f));
            _drag.MoveFinger(P(-4f, 8f));

            AssertItemAt(5.5f, 3f);
        }

        [Test]
        public void FastDiagonalExit_ParksWhereThePathCrossedTheEdge()
        {
            // From (3, 3) to (9, 6): the path crosses x = 6 halfway, at z = 4.5.
            _drag.MoveFinger(P(9f, 6f));

            AssertItemAt(5.5f, 4.5f);
        }

        [Test]
        public void FingerComingBack_IsFollowedAgain()
        {
            _drag.MoveFinger(P(9f, 3f));
            _drag.MoveFinger(P(2f, 1f));

            AssertItemAt(2f, 1f);
        }

        [Test]
        public void ItemStartingTooCloseToTheEdge_IsPulledInside()
        {
            _drag.Begin(P(0.1f, 5.95f), P(0.1f, 5.95f));

            AssertItemAt(0.5f, 5.5f);
        }

        private void AssertItemAt(float x, float z)
        {
            Assert.That(_drag.ItemPosition.x, Is.EqualTo(x).Within(Tolerance), "x");
            Assert.That(_drag.ItemPosition.y, Is.EqualTo(z).Within(Tolerance), "z");
        }

        private static Vector2 P(float x, float z) => new Vector2(x, z);
    }
}
