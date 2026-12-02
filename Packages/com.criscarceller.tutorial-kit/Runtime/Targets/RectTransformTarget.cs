using System;
using UnityEngine;

namespace TutorialKit
{
    /// <summary>A UI element, such as a button; unavailable while it is inactive.</summary>
    public sealed class RectTransformTarget : ITutorialTarget
    {
        // Main thread only, as all UI: one scratch array for every target.
        private static readonly Vector3[] Corners = new Vector3[4];

        private readonly RectTransform _rect;
        private Canvas _canvas;

        public RectTransformTarget(RectTransform rect) =>
            _rect = rect != null ? rect : throw new ArgumentNullException(nameof(rect));

        public bool TryGetScreenRect(out Rect screenRect)
        {
            if (_rect == null || !_rect.gameObject.activeInHierarchy)
            {
                screenRect = default;
                return false;
            }

            if (_canvas == null)
            {
                _canvas = _rect.GetComponentInParent<Canvas>().rootCanvas;
            }

            // An overlay canvas has no camera: its world space is screen space.
            Camera camera = _canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : _canvas.worldCamera;
            _rect.GetWorldCorners(Corners);
            Vector2 min = RectTransformUtility.WorldToScreenPoint(camera, Corners[0]);
            Vector2 max = min;
            for (int corner = 1; corner < Corners.Length; corner++)
            {
                Vector2 point = RectTransformUtility.WorldToScreenPoint(camera, Corners[corner]);
                min = Vector2.Min(min, point);
                max = Vector2.Max(max, point);
            }

            screenRect = Rect.MinMaxRect(min.x, min.y, max.x, max.y);
            return true;
        }
    }
}
