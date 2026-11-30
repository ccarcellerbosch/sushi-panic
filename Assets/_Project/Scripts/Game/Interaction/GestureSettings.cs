using UnityEngine;

namespace SushiPanic.Game.Interaction
{
    /// <summary>Gesture tuning. Thresholds are physical sizes so they feel the same on every screen density.</summary>
    [CreateAssetMenu(menuName = "Sushi Panic/Gesture Settings", fileName = "GestureSettings")]
    public sealed class GestureSettings : ScriptableObject
    {
        [Tooltip("How far a finger travels before a press becomes a drag or a pan.")]
        [SerializeField, Min(0.5f)] private float _dragThresholdMillimetres = 2.5f;

        [Tooltip("Longest press that still counts as a tap.")]
        [SerializeField, Min(0.05f)] private float _tapMaxDurationSeconds = 0.4f;

        [Tooltip("Zoom factor per mouse-wheel notch (editor and desktop only).")]
        [SerializeField, Min(1f)] private float _mouseWheelZoomStep = 1.12f;

        public float DragThresholdMillimetres => _dragThresholdMillimetres;
        public float TapMaxDurationSeconds => _tapMaxDurationSeconds;
        public float MouseWheelZoomStep => _mouseWheelZoomStep;
    }
}
