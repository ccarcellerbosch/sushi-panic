using UnityEngine;

namespace SushiPanic.Game.Interaction
{
    /// <summary>
    /// A world object that can be picked up and dragged (merge items, furniture in edit mode). Needs a collider on the
    /// Interactable layer. Contract: <see cref="OnPressed"/> is followed by exactly one of <see cref="OnReleased"/> or
    /// <see cref="OnDragBegin"/>; drag callbacks receive the camera ray under the finger, and each object decides
    /// which surface it slides on.
    /// </summary>
    public interface IDraggable
    {
        void OnPressed();
        void OnReleased();
        void OnDragBegin(Ray ray);
        void OnDrag(Ray ray);
        void OnDragEnd(Ray ray, bool cancelled);
    }
}
