using UnityEngine;

namespace SushiPanic.Game.Interaction
{
    /// <summary>A world object that reacts to a tap (stations, customers...). Needs a collider.</summary>
    public interface ITappable
    {
        void OnTapped();
    }

    /// <summary>
    /// A world object that can be picked up and dragged (merge items, furniture in edit mode). Needs a collider.
    /// <see cref="OnPressed"/> is followed by exactly one of <see cref="OnReleased"/> or <see cref="OnDragBegin"/>.
    /// Drag callbacks receive the camera ray under the finger; each object decides which surface it slides on.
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
