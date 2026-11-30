using SushiPanic.Feel;
using SushiPanic.Game.Board;
using SushiPanic.Game.Interaction;
using UnityEngine;

namespace SushiPanic.Game.Greybox
{
    /// <summary>
    /// M2 test harness: a token that can be picked up, dragged within the board and dropped on a cell. It checks
    /// gesture routing, drag confinement and touch-target size on device; real merge items replace it in M4.
    /// Sleeps (disables Update) whenever it is at rest.
    /// </summary>
    public sealed class DragTestToken : MonoBehaviour, IDraggable
    {
        private const float PositionSettledSqr = 1e-6f;

        [SerializeField, Min(0f)] private float _liftHeight = 0.35f;
        [SerializeField, Min(1f)] private float _followSharpness = 30f;
        [SerializeField, Min(1f)] private float _pickedScale = 1.2f;
        [SerializeField, Min(0.1f)] private float _scaleFrequency = 6f;
        [SerializeField, Range(0f, 1f)] private float _scaleDampingRatio = 0.45f;

        private BoardGrid _board;
        private BoardDragConfinement _confinement;
        private Vector3 _restPosition;
        private Vector3 _targetPosition;
        private float _restHeight;
        private Vector3 _baseScale;
        private Spring _scale = new Spring(1f);
        private float _targetScale = 1f;

        public void Initialize(BoardGrid board)
        {
            _board = board;
            _confinement = new BoardDragConfinement(board.SurfaceRect, board.CellSize * 0.5f);
            _baseScale = transform.localScale;
            _restHeight = transform.position.y - board.SurfaceHeight;
            _restPosition = transform.position;
            _targetPosition = _restPosition;
            enabled = false;
        }

        public void OnPressed() => SetTargetScale(_pickedScale);

        public void OnReleased() => SetTargetScale(1f);

        public void OnDragBegin(Ray ray)
        {
            SetTargetScale(_pickedScale);
            Vector2 rest = ToBoardPlane(_restPosition);
            _confinement.Begin(rest, TryGetFinger(ray, out Vector2 finger) ? finger : rest);
            FollowConfinedItem();
        }

        public void OnDrag(Ray ray)
        {
            if (TryGetFinger(ray, out Vector2 finger))
            {
                _confinement.MoveFinger(finger);
                FollowConfinedItem();
            }
        }

        public void OnDragEnd(Ray ray, bool cancelled)
        {
            // The item never leaves the board, so a drop anywhere lands on the cell under the item, not the finger.
            Vector2 item = _confinement.ItemPosition;
            var itemOnSurface = new Vector3(item.x, _board.SurfaceHeight, item.y);
            if (!cancelled && _board.TryGetCell(itemOnSurface, out Vector2Int cell))
            {
                _restPosition = _board.GetCellCenter(cell) + Vector3.up * _restHeight;
            }

            _targetPosition = _restPosition;
            SetTargetScale(1f);
        }

        private void Update()
        {
            float deltaTime = Time.deltaTime;
            transform.position = Vector3.Lerp(transform.position, _targetPosition, 1f - Mathf.Exp(-_followSharpness * deltaTime));
            _scale.Step(_targetScale, _scaleFrequency, _scaleDampingRatio, deltaTime);
            transform.localScale = _baseScale * _scale.Value;

            bool isAtTarget = (transform.position - _targetPosition).sqrMagnitude < PositionSettledSqr;
            if (isAtTarget && _scale.IsSettled(_targetScale))
            {
                transform.position = _targetPosition;
                transform.localScale = _baseScale * _targetScale;
                enabled = false;
            }
        }

        private void FollowConfinedItem()
        {
            Vector2 item = _confinement.ItemPosition;
            _targetPosition = new Vector3(item.x, _board.SurfaceHeight + _restHeight + _liftHeight, item.y);
            enabled = true;
        }

        private void SetTargetScale(float scale)
        {
            _targetScale = scale;
            enabled = true;
        }

        private bool TryGetFinger(Ray ray, out Vector2 finger)
        {
            bool hit = _board.TryRaycastSurface(ray, out Vector3 point);
            finger = ToBoardPlane(point);
            return hit;
        }

        private static Vector2 ToBoardPlane(Vector3 world) => new Vector2(world.x, world.z);
    }
}
