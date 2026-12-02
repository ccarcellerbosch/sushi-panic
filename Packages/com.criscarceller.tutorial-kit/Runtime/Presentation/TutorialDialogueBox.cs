using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace TutorialKit
{
    /// <summary>
    /// The box a line of dialogue shows in: the text writes itself out, a speaker's portrait and name show when a
    /// character talks, and a "tap to continue" hint shows once a line that waits for a tap is written. It pops in
    /// when it appears and sits at the top or the bottom of the screen. Sleeps once the line is written.
    /// </summary>
    public sealed class TutorialDialogueBox : MonoBehaviour
    {
        // TextMesh Pro's own "no limit".
        private const int AllCharacters = 99999;

        [SerializeField] private RectTransform _box;
        [SerializeField] private TMP_Text _text;
        [Tooltip("The portrait and the name, shown when a character speaks.")]
        [SerializeField] private GameObject _speaker;
        [SerializeField] private Image _portrait;
        [SerializeField] private TMP_Text _speakerName;
        [Tooltip("Shown once a line that waits for a tap is written.")]
        [SerializeField] private GameObject _continueHint;

        [Header("Placement, in canvas units from the screen's edge")]
        [SerializeField] private float _topMargin = 300f;
        [SerializeField] private float _bottomMargin = 420f;

        [Header("Feel")]
        [SerializeField, Min(1f)] private float _charactersPerSecond = 50f;
        [SerializeField, Min(0.01f)] private float _popSeconds = 0.3f;
        [SerializeField, Range(0.1f, 1f)] private float _popStartScale = 0.85f;
        [Tooltip("A tap this soon after a line shows is ignored, so a double tap doesn't skip a line unread.")]
        [SerializeField, Min(0f)] private float _minSecondsShown = 0.3f;

        private int _length;
        private int _visible;
        private float _written;
        private float _popTime;
        private float _shownAt;

        public bool IsShown => _box.gameObject.activeSelf;
        public bool IsWriting => _visible < _length;
        public bool WaitsForTap { get; private set; }
        public bool CanContinue => !IsWriting && Time.unscaledTime - _shownAt >= _minSecondsShown;

        public void Show(DialogueLine line, bool isAtTop)
        {
            // Active before the text is measured: TextMesh Pro lays out nothing for a text that was never enabled.
            if (!IsShown)
            {
                _popTime = 0f;
                _box.localScale = Vector3.one * _popStartScale;
                _box.gameObject.SetActive(true);
            }

            _text.text = line.Text;
            _text.maxVisibleCharacters = 0;
            _text.ForceMeshUpdate();
            _length = _text.textInfo.characterCount;

            // Nothing measured means nothing to write out: show the line whole rather than an empty box.
            if (_length == 0)
            {
                _text.maxVisibleCharacters = AllCharacters;
            }

            _visible = 0;
            _written = 0f;
            _shownAt = Time.unscaledTime;
            WaitsForTap = line.WaitsForTap;

            bool hasSpeaker = line.Speaker != null;
            _speaker.SetActive(hasSpeaker);
            if (hasSpeaker)
            {
                _portrait.sprite = line.Speaker.Portrait;
                _speakerName.text = line.Speaker.Name;
            }

            _continueHint.SetActive(false);
            Place(isAtTop);
            enabled = true;
        }

        public void FinishWriting() => _written = _length;

        public void Hide()
        {
            _box.gameObject.SetActive(false);
            enabled = false;
        }

        private void Update()
        {
            float deltaTime = Time.unscaledDeltaTime;
            _written = Mathf.Min(_length, _written + deltaTime * _charactersPerSecond);
            int visible = Mathf.CeilToInt(_written);
            if (visible != _visible)
            {
                _visible = visible;
                _text.maxVisibleCharacters = visible;
            }

            _popTime += deltaTime;
            float pop = Mathf.Clamp01(_popTime / _popSeconds);
            _box.localScale = Vector3.one * Mathf.LerpUnclamped(_popStartScale, 1f, KitEase.OutBack(pop));

            bool isHintShown = WaitsForTap && !IsWriting;
            if (_continueHint.activeSelf != isHintShown)
            {
                _continueHint.SetActive(isHintShown);
            }

            if (!IsWriting && pop >= 1f)
            {
                enabled = false;
            }
        }

        // The box keeps its centre pivot, so it pops from its middle wherever it sits.
        private void Place(bool isAtTop)
        {
            Vector2 anchor = isAtTop ? new Vector2(0.5f, 1f) : new Vector2(0.5f, 0f);
            _box.anchorMin = anchor;
            _box.anchorMax = anchor;
            float halfHeight = _box.rect.height * 0.5f;
            _box.anchoredPosition = new Vector2(0f, isAtTop ? -_topMargin - halfHeight : _bottomMargin + halfHeight);
        }
    }
}
