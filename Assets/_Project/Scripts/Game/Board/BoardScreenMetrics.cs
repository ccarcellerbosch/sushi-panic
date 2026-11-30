using UnityEngine;

namespace SushiPanic.Game.Board
{
    /// <summary>
    /// Measures how big the board looks on screen. Used by the debug HUD on device and by the framing capture
    /// tool, to check the spec's touch-target rule (cells ≥ 8 mm).
    /// </summary>
    public static class BoardScreenMetrics
    {
        private const float MillimetresPerInch = 25.4f;

        /// <summary>Screen-space bounding box (pixels) of the cell nearest the board centre.</summary>
        public static Vector2 MeasureCellPixels(Camera camera, BoardGrid board, Vector2 screenSize)
        {
            Vector3 center = board.GetCellCenter(new Vector2Int(board.Columns / 2, board.Rows / 2));
            float half = board.CellSize * 0.5f;
            return MeasureQuad(camera, center, half, half, screenSize);
        }

        /// <summary>Screen-space bounding box (pixels) of the whole board.</summary>
        public static Vector2 MeasureBoardPixels(Camera camera, BoardGrid board, Vector2 screenSize) =>
            MeasureQuad(camera, board.Center, board.Columns * board.CellSize * 0.5f, board.Rows * board.CellSize * 0.5f, screenSize);

        public static float PixelsToMillimetres(float pixels, float dpi) => pixels / dpi * MillimetresPerInch;

        private static Vector2 MeasureQuad(Camera camera, Vector3 center, float halfX, float halfZ, Vector2 screenSize)
        {
            var min = new Vector2(float.MaxValue, float.MaxValue);
            var max = new Vector2(float.MinValue, float.MinValue);

            for (int corner = 0; corner < 4; corner++)
            {
                float signX = (corner & 1) == 0 ? -1f : 1f;
                float signZ = (corner & 2) == 0 ? -1f : 1f;
                Vector3 viewport = camera.WorldToViewportPoint(center + new Vector3(signX * halfX, 0f, signZ * halfZ));
                var point = new Vector2(viewport.x * screenSize.x, viewport.y * screenSize.y);
                min = Vector2.Min(min, point);
                max = Vector2.Max(max, point);
            }

            return max - min;
        }
    }
}
