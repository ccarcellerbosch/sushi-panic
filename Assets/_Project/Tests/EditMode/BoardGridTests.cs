using NUnit.Framework;
using SushiPanic.Game.Board;
using UnityEngine;

namespace SushiPanic.Tests.EditMode
{
    public sealed class BoardGridTests
    {
        private GameObject _gameObject;
        private BoardGrid _board;

        [SetUp]
        public void SetUp()
        {
            _gameObject = new GameObject("Board");
            _gameObject.transform.position = new Vector3(-1.8f, 0.3f, -4.2f);
            _board = _gameObject.AddComponent<BoardGrid>();
            _board.Configure(6, 6, 0.6f);
        }

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(_gameObject);

        [Test]
        public void EveryCellCentre_MapsBackToItsCell()
        {
            for (int x = 0; x < 6; x++)
            {
                for (int y = 0; y < 6; y++)
                {
                    var cell = new Vector2Int(x, y);
                    Assert.That(_board.TryGetCell(_board.GetCellCenter(cell), out Vector2Int found), Is.True);
                    Assert.That(found, Is.EqualTo(cell));
                }
            }
        }

        [TestCase(-1.85f, -3f)]
        [TestCase(1.85f, -3f)]
        [TestCase(0f, -4.25f)]
        [TestCase(0f, -0.55f)]
        public void PointsOutsideTheBoard_HaveNoCell(float x, float z)
        {
            Assert.That(_board.TryGetCell(new Vector3(x, 0.3f, z), out _), Is.False);
        }

        [Test]
        public void Centre_IsTheMiddleOfTheBoard()
        {
            Assert.That(Vector3.Distance(_board.Center, new Vector3(0f, 0.3f, -2.4f)), Is.LessThan(1e-4f));
        }

        [Test]
        public void SurfaceRaycast_HitsAtBoardHeight()
        {
            var ray = new Ray(new Vector3(0.2f, 10f, -2f), Vector3.down);

            Assert.That(_board.TryRaycastSurface(ray, out Vector3 point), Is.True);
            Assert.That(point.y, Is.EqualTo(0.3f).Within(1e-4f));
            Assert.That(point.x, Is.EqualTo(0.2f).Within(1e-4f));
        }
    }
}
