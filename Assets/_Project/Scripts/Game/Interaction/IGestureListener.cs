using UnityEngine;

namespace SushiPanic.Game.Interaction
{
    /// <summary>
    /// Receives gestures from <see cref="GestureRecognizer"/>. Positions are in screen pixels.
    /// Every <see cref="OnPress"/> is followed by exactly one of <see cref="OnTap"/>,
    /// <see cref="OnPressCancelled"/> or <see cref="OnDragBegin"/>.
    /// </summary>
    public interface IGestureListener
    {
        void OnPress(int pointerId, Vector2 position, PointerTargetKind kind);
        void OnPressCancelled(int pointerId);
        void OnTap(int pointerId, Vector2 position);

        void OnDragBegin(int pointerId, Vector2 position);
        void OnDrag(int pointerId, Vector2 position);
        void OnDragEnd(int pointerId, Vector2 position, bool cancelled);

        void OnPanBegin(Vector2 position);
        void OnPan(Vector2 previous, Vector2 current, float deltaTime);
        void OnPanEnd();

        void OnPinchBegin(Vector2 center);
        void OnPinch(Vector2 previousCenter, Vector2 center, float scale);
        void OnPinchEnd();
    }
}
