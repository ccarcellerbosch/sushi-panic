using SushiPanic.Domain.Floor;
using UnityEngine;

namespace SushiPanic.Game.Dining
{
    /// <summary>
    /// Maps the domain floor grid (spec §9) to world space. The transform sits on the floor at the outer corner of
    /// cell (0, 0); columns run along +X and rows along +Z, like the board.
    /// </summary>
    public sealed class DiningFloor : MonoBehaviour
    {
        [SerializeField, Min(1)] private int _columns = 14;
        [SerializeField, Min(1)] private int _rows = 19;
        [SerializeField, Min(0.05f)] private float _cellSize = 0.5f;

        public int Columns => _columns;
        public int Rows => _rows;

        public void Configure(int columns, int rows, float cellSize)
        {
            _columns = Mathf.Max(1, columns);
            _rows = Mathf.Max(1, rows);
            _cellSize = Mathf.Max(0.05f, cellSize);
        }

        public Vector3 CellCenter(FloorCell cell) =>
            transform.position + new Vector3((cell.X + 0.5f) * _cellSize, 0f, (cell.Y + 0.5f) * _cellSize);

        /// <summary>The middle of a block of cells, such as a table.</summary>
        public Vector3 AreaCenter(FloorRect area) =>
            transform.position + new Vector3((area.X + area.Width * 0.5f) * _cellSize, 0f, (area.Y + area.Height * 0.5f) * _cellSize);

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(0.4f, 0.8f, 1f, 0.5f);
            Vector3 origin = transform.position;
            for (int x = 0; x <= _columns; x++)
            {
                Vector3 start = origin + new Vector3(x * _cellSize, 0.02f, 0f);
                Gizmos.DrawLine(start, start + new Vector3(0f, 0f, _rows * _cellSize));
            }

            for (int z = 0; z <= _rows; z++)
            {
                Vector3 start = origin + new Vector3(0f, 0.02f, z * _cellSize);
                Gizmos.DrawLine(start, start + new Vector3(_columns * _cellSize, 0f, 0f));
            }
        }
    }
}
