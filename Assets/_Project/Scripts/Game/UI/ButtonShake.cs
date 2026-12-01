using SushiPanic.Feel;
using UnityEngine;

namespace SushiPanic.Game.UI
{
    /// <summary>Shakes a UI element sideways to say "no", then puts it back. Sleeps (disables Update) when done.</summary>
    public sealed class ButtonShake : MonoBehaviour
    {
        [SerializeField] private RectTransform _target;

        private Vector2 _restPosition;
        private Shake _shake;

        private void Awake()
        {
            _restPosition = _target.anchoredPosition;
            enabled = false;
        }

        public void Play(ShakeTuning tuning)
        {
            _shake = tuning.Start();
            enabled = true;
        }

        private void Update()
        {
            float offset = _shake.Step(Time.unscaledDeltaTime);
            _target.anchoredPosition = _restPosition + new Vector2(offset, 0f);
            if (!_shake.IsRunning)
            {
                _target.anchoredPosition = _restPosition;
                enabled = false;
            }
        }
    }
}
