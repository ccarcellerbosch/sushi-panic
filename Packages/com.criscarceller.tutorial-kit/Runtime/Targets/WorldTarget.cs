using System;
using UnityEngine;

namespace TutorialKit
{
    /// <summary>
    /// A round spot in the world, seen through a camera: a transform, or a point the game works out every frame. The
    /// radius is in world units, so the spot keeps its size on screen as the camera zooms.
    /// </summary>
    public sealed class WorldTarget : ITutorialTarget
    {
        private readonly Camera _camera;
        private readonly Transform _transform;
        private readonly Vector3 _offset;
        private readonly WorldPointSource _point;
        private readonly float _radius;

        /// <param name="offset">From the transform's pivot to the middle of what the player should touch.</param>
        public WorldTarget(Camera camera, Transform transform, float radius, Vector3 offset = default)
            : this(camera, radius)
        {
            _transform = transform != null ? transform : throw new ArgumentNullException(nameof(transform));
            _offset = offset;
        }

        public WorldTarget(Camera camera, WorldPointSource point, float radius)
            : this(camera, radius)
        {
            _point = point ?? throw new ArgumentNullException(nameof(point));
        }

        private WorldTarget(Camera camera, float radius)
        {
            _camera = camera != null ? camera : throw new ArgumentNullException(nameof(camera));
            _radius = radius;
        }

        public bool TryGetScreenRect(out Rect screenRect)
        {
            screenRect = default;
            if (!TryGetCentre(out Vector3 centre))
            {
                return false;
            }

            Vector3 screen = _camera.WorldToScreenPoint(centre);
            if (screen.z <= 0f)
            {
                return false;
            }

            Vector3 edge = _camera.WorldToScreenPoint(centre + _camera.transform.right * _radius);
            float radius = Vector2.Distance(screen, edge);
            screenRect = new Rect(screen.x - radius, screen.y - radius, radius * 2f, radius * 2f);
            return true;
        }

        private bool TryGetCentre(out Vector3 centre)
        {
            if (_point != null)
            {
                return _point(out centre);
            }

            if (_transform == null || !_transform.gameObject.activeInHierarchy)
            {
                centre = default;
                return false;
            }

            centre = _transform.position + _offset;
            return true;
        }
    }
}
