using UnityEngine;

namespace TutorialKit
{
    /// <summary>
    /// The hand (or paw) that shows where to act: it presses on a target again and again, or slides from one target to
    /// another for a drag. The overlay moves it every frame, so it follows targets that move.
    /// </summary>
    public sealed class TutorialPointer : MonoBehaviour
    {
        [Tooltip("From the target to the pointer, in canvas units, so it doesn't hide what it points at.")]
        [SerializeField] private Vector2 _offset = new Vector2(40f, -50f);

        [Header("Tap")]
        [SerializeField, Min(0.1f)] private float _tapSeconds = 0.9f;
        [Tooltip("How high it lifts between presses, in canvas units.")]
        [SerializeField, Min(0f)] private float _tapLift = 18f;

        [Header("Drag")]
        [Tooltip("One slide and a short rest at the end.")]
        [SerializeField, Min(0.1f)] private float _dragSeconds = 1.4f;
        [Tooltip("The part of the cycle spent sliding; the rest rests at the end, as a finger would.")]
        [SerializeField, Range(0.1f, 1f)] private float _dragShare = 0.75f;

        private float _time;

        public bool IsShown => gameObject.activeSelf;

        public void SetShown(bool isShown)
        {
            if (isShown == IsShown)
            {
                return;
            }

            _time = 0f;
            gameObject.SetActive(isShown);
        }

        /// <summary>Places the pointer for this frame; both points are in the canvas's world space.</summary>
        public void Track(PointerGesture gesture, Vector3 target, Vector3 dragTo, float deltaTime)
        {
            _time += deltaTime;

            // Canvas units become world units through the canvas scale, so the pointer keeps its place on any screen.
            float scale = transform.lossyScale.x;
            Vector3 position;
            if (gesture == PointerGesture.Drag)
            {
                float cycle = _time % _dragSeconds / _dragSeconds;
                position = Vector3.Lerp(target, dragTo, KitEase.SmoothStep(Mathf.Clamp01(cycle / _dragShare)));
            }
            else
            {
                float lift = Mathf.Abs(Mathf.Sin(_time * Mathf.PI / _tapSeconds)) * _tapLift;
                position = target + Vector3.up * (lift * scale);
            }

            transform.position = position + (Vector3)(_offset * scale);
        }
    }
}
