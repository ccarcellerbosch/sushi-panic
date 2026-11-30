using UnityEngine;

namespace SushiPanic.Game.Board
{
    /// <summary>
    /// Keeps a dragged board item on the board: it follows the finger while the finger is over the board, holds where
    /// the finger crossed the edge, and follows again when the finger comes back. Works in board-plane XZ coordinates.
    /// </summary>
    public sealed class BoardDragConfinement
    {
        private readonly Rect _board;
        private readonly Rect _itemArea;

        private Vector2 _lastFingerOnBoard;
        private bool _isFingerOnBoard;

        /// <param name="board">Board surface in XZ (x = X, y = Z).</param>
        /// <param name="itemInset">How far the item centre stays from the edge, so the whole item stays on the board.</param>
        public BoardDragConfinement(Rect board, float itemInset)
        {
            _board = board;
            float inset = Mathf.Clamp(itemInset, 0f, Mathf.Min(board.width, board.height) * 0.5f);
            _itemArea = Rect.MinMaxRect(board.xMin + inset, board.yMin + inset, board.xMax - inset, board.yMax - inset);
        }

        public Vector2 ItemPosition { get; private set; }

        public void Begin(Vector2 itemPosition, Vector2 finger)
        {
            ItemPosition = ClampToItemArea(itemPosition);
            _isFingerOnBoard = _board.Contains(finger);
            _lastFingerOnBoard = _isFingerOnBoard ? finger : ItemPosition;
        }

        public void MoveFinger(Vector2 finger)
        {
            if (_board.Contains(finger))
            {
                _isFingerOnBoard = true;
                _lastFingerOnBoard = finger;
                ItemPosition = ClampToItemArea(finger);
                return;
            }

            if (!_isFingerOnBoard)
            {
                return;
            }

            // The finger just left: park the item where its path crossed the edge, even after a fast swipe.
            _isFingerOnBoard = false;
            ItemPosition = ClampToItemArea(EdgeCrossing(_lastFingerOnBoard, finger));
        }

        private Vector2 EdgeCrossing(Vector2 inside, Vector2 outside)
        {
            Vector2 delta = outside - inside;
            float t = Mathf.Min(1f, Mathf.Min(
                FractionToEdge(inside.x, delta.x, _board.xMin, _board.xMax),
                FractionToEdge(inside.y, delta.y, _board.yMin, _board.yMax)));
            return inside + delta * t;
        }

        private static float FractionToEdge(float start, float delta, float min, float max)
        {
            if (delta > 0f)
            {
                return (max - start) / delta;
            }

            return delta < 0f ? (min - start) / delta : float.PositiveInfinity;
        }

        private Vector2 ClampToItemArea(Vector2 point) => new Vector2(
            Mathf.Clamp(point.x, _itemArea.xMin, _itemArea.xMax),
            Mathf.Clamp(point.y, _itemArea.yMin, _itemArea.yMax));
    }
}
