using SushiPanic.Feel;
using SushiPanic.Game.Interaction;
using UnityEngine;

namespace SushiPanic.Game.Feedback
{
    /// <summary>
    /// Squash-and-stretch punch when tapped, driven by a spring. Scales around the object's pivot, so place the
    /// pivot at the base for a grounded squash. Sleeps (disables itself) when the spring settles.
    /// </summary>
    public sealed class SquashOnTap : MonoBehaviour, ITappable
    {
        [SerializeField] private float _impulse = 7f;
        [SerializeField, Min(0.1f)] private float _frequency = 5f;
        [SerializeField, Range(0f, 1f)] private float _dampingRatio = 0.3f;
        [Tooltip("How much the sides bulge for each unit of vertical squash (volume preservation).")]
        [SerializeField, Range(0f, 1f)] private float _bulge = 0.5f;

        private Vector3 _baseScale;
        private Spring _spring;

        private void Awake()
        {
            _baseScale = transform.localScale;
            enabled = false;
        }

        public void OnTapped()
        {
            _spring.Impulse(_impulse);
            enabled = true;
        }

        private void Update()
        {
            _spring.Step(0f, _frequency, _dampingRatio, Time.deltaTime);
            float squash = _spring.Value;
            transform.localScale = Vector3.Scale(_baseScale, new Vector3(1f + squash * _bulge, 1f - squash, 1f + squash * _bulge));

            if (_spring.IsSettled(0f))
            {
                _spring = default;
                transform.localScale = _baseScale;
                enabled = false;
            }
        }
    }
}
