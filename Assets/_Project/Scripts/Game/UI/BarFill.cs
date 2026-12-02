using UnityEngine;

namespace SushiPanic.Game.UI
{
    /// <summary>
    /// A world-space bar that empties towards its left end: it scales the fill along its local X and slides it so the
    /// left edge stays put. Remembers the fill's full size from when it is made.
    /// </summary>
    public readonly struct BarFill
    {
        private readonly Transform _fill;
        private readonly Vector3 _fullScale;
        private readonly Vector3 _fullPosition;

        public BarFill(Transform fill)
        {
            _fill = fill;
            _fullScale = fill.localScale;
            _fullPosition = fill.localPosition;
        }

        public void Show(float fraction)
        {
            fraction = Mathf.Clamp01(fraction);
            Vector3 scale = _fullScale;
            scale.x *= fraction;
            _fill.localScale = scale;
            _fill.localPosition = _fullPosition - new Vector3(_fullScale.x * (1f - fraction) * 0.5f, 0f, 0f);
        }
    }
}
