using UnityEngine;

namespace TutorialKit
{
    /// <summary>
    /// An object the tutorial keeps hidden until it gets to it, such as a shop button. It is hidden at start unless its
    /// feature was revealed in an earlier session, and pops in when a <see cref="RevealStep"/> reveals the feature. It
    /// switches its own GameObject on and off, so put it on one nothing else switches.
    /// </summary>
    public sealed class TutorialRevealable : MonoBehaviour
    {
        // Never quite zero: a lit mesh at scale zero has no valid normals, which bloom smears into black squares.
        private const float MinScale = 0.01f;

        [Tooltip("The name a RevealStep reveals it by; several objects may share one.")]
        [SerializeField] private string _feature;
        [SerializeField, Min(0.01f)] private float _popSeconds = 0.45f;

        private Vector3 _restScale;
        private bool _hasRestScale;
        private float _popTime;

        public string Feature => _feature;

        public void SetShown(bool isShown)
        {
            RememberRestScale();
            enabled = false;
            transform.localScale = _restScale;
            gameObject.SetActive(isShown);
        }

        public void Pop()
        {
            RememberRestScale();
            _popTime = 0f;
            transform.localScale = _restScale * MinScale;
            gameObject.SetActive(true);
            enabled = true;
        }

        private void Update()
        {
            _popTime += Time.unscaledDeltaTime;
            float progress = Mathf.Clamp01(_popTime / _popSeconds);
            transform.localScale = _restScale * Mathf.Max(MinScale, KitEase.OutBack(progress));
            if (progress >= 1f)
            {
                transform.localScale = _restScale;
                enabled = false;
            }
        }

        // The scale it was built with; taken the first time, since it may start hidden and never have woken up.
        private void RememberRestScale()
        {
            if (!_hasRestScale)
            {
                _restScale = transform.localScale;
                _hasRestScale = true;
            }
        }
    }
}
