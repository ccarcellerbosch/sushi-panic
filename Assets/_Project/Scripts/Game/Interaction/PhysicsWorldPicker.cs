using System;
using UnityEngine;

namespace SushiPanic.Game.Interaction
{
    /// <summary>Picks with one physics raycast against the given layers (the Interactable layer in game).</summary>
    public sealed class PhysicsWorldPicker : IWorldPicker
    {
        private const float MaxPickDistance = 500f;

        private readonly Camera _camera;
        private readonly int _layerMask;

        public PhysicsWorldPicker(Camera camera, int layerMask)
        {
            _camera = camera != null ? camera : throw new ArgumentNullException(nameof(camera));
            _layerMask = layerMask;
        }

        public Ray ScreenRay(Vector2 screenPosition) => _camera.ScreenPointToRay(screenPosition);

        public PickResult Pick(Vector2 screenPosition)
        {
            if (!Physics.Raycast(ScreenRay(screenPosition), out RaycastHit hit, MaxPickDistance, _layerMask, QueryTriggerInteraction.Collide))
            {
                return PickResult.Nothing;
            }

            Collider collider = hit.collider;
            return new PickResult(collider.GetComponentInParent<ITappable>(), collider.GetComponentInParent<IDraggable>());
        }
    }
}
