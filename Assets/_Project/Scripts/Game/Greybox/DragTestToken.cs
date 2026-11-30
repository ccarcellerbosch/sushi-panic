using SushiPanic.Feel;
using SushiPanic.Game.Board;
using SushiPanic.Game.Interaction;
using UnityEngine;

namespace SushiPanic.Game.Greybox
{
    /// <summary>
    /// M2 test harness: a token you can pick up, drag across the board and drop on a cell. It exists to check
    /// gesture routing and touch-target size on device; real merge items replace it in M4.
    /// </summary>
    public sealed class DragTestToken : MonoBehaviour, IDraggable
    {
        [SerializeField, Min(0f)] private float _liftHeight = 0.35f;
        [SerializeField, Min(1f)] private float _followSharpness = 30f;
        [SerializeField, Min(1f)] private float _pickedScale = 1.2f;
        [SerializeField, Min(0.1f)] private float _scaleFrequency = 6f;
        [SerializeField, Range(0f, 1f)] private float _scaleDampingRatio = 0.45f;

        private BoardGrid _board;
        private Vector3 _restPosition;
        private Vector3 _targetPosition;
        private float _restHeight;
        private Vector3 _baseScale;
        private Spring _scale = new Spring(1f);
        private float _targetScale = 1f;

        public void Initialize(BoardGrid board)
        {
            _board = board;
            _baseScale = transform.localScale;
            _restHeight = transform.position.y - board.SurfaceHeight;
            _restPosition = transform.position;
            _targetPosition = _restPosition;
        }

        public void OnPressed() => _targetScale = _pickedScale;

        public void OnReleased() => _targetScale = 1f;

        public void OnDragBegin(Ray ray)
        {
            _targetScale = _pickedScale;
            OnDrag(ray);
        }

        public void OnDrag(Ray ray)
        {
            if (_board.TryRaycastSurface(ray, out Vector3 point))
            {
                _targetPosition = point + Vector3.up * (_restHeight + _liftHeight);
            }
        }

        public void OnDragEnd(Ray ray, bool cancelled)
        {
            _targetScale = 1f;
            if (!cancelled && _board.TryRaycastSurface(ray, out Vector3 point) && _board.TryGetCell(point, out Vector2Int cell))
            {
                _restPosition = _board.GetCellCenter(cell) + Vector3.up * _restHeight;
            }

            _targetPosition = _restPosition;
        }

        private void Update()
        {
            if (_board == null)
            {
                return;
            }

            float deltaTime = Time.deltaTime;
            transform.position = Vector3.Lerp(transform.position, _targetPosition, 1f - Mathf.Exp(-_followSharpness * deltaTime));
            _scale.Step(_targetScale, _scaleFrequency, _scaleDampingRatio, deltaTime);
            transform.localScale = _baseScale * _scale.Value;
        }
    }
}
