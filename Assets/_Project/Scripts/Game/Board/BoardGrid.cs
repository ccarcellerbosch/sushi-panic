using SushiPanic.Domain.Board;
using UnityEngine;

namespace SushiPanic.Game.Board
{
    /// <summary>
    /// Maps board cells to world space. The transform sits on the board's top surface at the outer corner of
    /// cell (0, 0). The grid is axis-aligned: columns run along +X, rows along +Z. Cell indices follow the domain:
    /// <c>index = y * Columns + x</c>, with row 0 nearest the player.
    /// </summary>
    public sealed class BoardGrid : MonoBehaviour
    {
        [SerializeField, Min(1)] private int _columns = 6;
        [SerializeField, Min(1)] private int _rows = 6;
        [SerializeField, Min(0.05f)] private float _cellSize = 0.6f;

        public int Columns => _columns;
        public int Rows => _rows;
        public float CellSize => _cellSize;
        public float SurfaceHeight => transform.position.y;
        public Vector3 Center => transform.position + new Vector3(_columns * _cellSize * 0.5f, 0f, _rows * _cellSize * 0.5f);

        /// <summary>The board surface in XZ (x = world X, y = world Z).</summary>
        public Rect SurfaceRect => new Rect(transform.position.x, transform.position.z, _columns * _cellSize, _rows * _cellSize);

        public void Configure(int columns, int rows, float cellSize)
        {
            _columns = Mathf.Max(1, columns);
            _rows = Mathf.Max(1, rows);
            _cellSize = Mathf.Max(0.05f, cellSize);
        }

        public Vector3 GetCellCenter(Vector2Int cell) => ToWorld(new BoardPoint(cell.x, cell.y));

        public Vector3 GetCellCenter(int index) => GetCellCenter(CellAt(index));

        public int IndexOf(Vector2Int cell) => cell.y * _columns + cell.x;

        public Vector2Int CellAt(int index) => new Vector2Int(index % _columns, index / _columns);

        /// <summary>A domain board point on the surface. Points may lie off the board, like a station's output.</summary>
        public Vector3 ToWorld(BoardPoint point) =>
            transform.position + new Vector3((point.X + 0.5f) * _cellSize, 0f, (point.Y + 0.5f) * _cellSize);

        public bool TryGetCell(Vector3 worldPoint, out Vector2Int cell)
        {
            Vector3 local = worldPoint - transform.position;
            cell = new Vector2Int(Mathf.FloorToInt(local.x / _cellSize), Mathf.FloorToInt(local.z / _cellSize));
            return cell.x >= 0 && cell.x < _columns && cell.y >= 0 && cell.y < _rows;
        }

        public bool TryGetCellIndex(Vector3 worldPoint, out int index)
        {
            bool isOnBoard = TryGetCell(worldPoint, out Vector2Int cell);
            index = isOnBoard ? IndexOf(cell) : -1;
            return isOnBoard;
        }

        /// <summary>Intersects a ray with the (infinite) board surface plane.</summary>
        public bool TryRaycastSurface(Ray ray, out Vector3 point)
        {
            var plane = new Plane(Vector3.up, transform.position);
            if (plane.Raycast(ray, out float distance))
            {
                point = ray.GetPoint(distance);
                return true;
            }

            point = default;
            return false;
        }

        private void OnDrawGizmos()
        {
            Gizmos.color = new Color(1f, 0.85f, 0.3f, 0.8f);
            Vector3 origin = transform.position;
            float width = _columns * _cellSize;
            float depth = _rows * _cellSize;

            for (int x = 0; x <= _columns; x++)
            {
                Vector3 start = origin + new Vector3(x * _cellSize, 0.01f, 0f);
                Gizmos.DrawLine(start, start + new Vector3(0f, 0f, depth));
            }

            for (int z = 0; z <= _rows; z++)
            {
                Vector3 start = origin + new Vector3(0f, 0.01f, z * _cellSize);
                Gizmos.DrawLine(start, start + new Vector3(width, 0f, 0f));
            }
        }
    }
}
