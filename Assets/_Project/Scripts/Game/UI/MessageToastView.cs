using TMPro;
using UnityEngine;

namespace SushiPanic.Game.UI
{
    /// <summary>
    /// A short message that shows for a moment and goes, such as "Some dishes are missing!". A new message replaces
    /// the one on screen and restarts the clock. Sleeps (disables Update) while hidden.
    /// </summary>
    public sealed class MessageToastView : MonoBehaviour
    {
        [SerializeField] private GameObject _panel;
        [SerializeField] private TMP_Text _message;
        [SerializeField, Min(0.1f)] private float _durationSeconds = 2f;

        private float _remainingSeconds;

        private void Awake() => Hide();

        public void Show(string message)
        {
            _message.text = message;
            _remainingSeconds = _durationSeconds;
            _panel.SetActive(true);
            enabled = true;
        }

        private void Update()
        {
            _remainingSeconds -= Time.unscaledDeltaTime;
            if (_remainingSeconds <= 0f)
            {
                Hide();
            }
        }

        private void Hide()
        {
            _panel.SetActive(false);
            enabled = false;
        }
    }
}
