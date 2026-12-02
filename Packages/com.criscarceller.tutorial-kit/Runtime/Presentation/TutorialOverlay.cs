using System;
using UnityEngine;

namespace TutorialKit
{
    /// <summary>
    /// The uGUI stage: a blocker that holds touches back except over the step's target, shades that dim the rest of
    /// the screen, a pointer and a dialogue box. Put it last under the canvas root, above every panel. Any input that
    /// ignores touches on UI (an EventSystem raycast) is gated by it for free, which is how world input stays behind
    /// it too. Hides are applied at the end of the frame, so one step handing over to the next doesn't flicker.
    /// </summary>
    public sealed class TutorialOverlay : MonoBehaviour, ITutorialStage
    {
        [SerializeField] private TutorialBlocker _blocker;
        [Tooltip("Covers the whole screen; the shades are laid out inside it.")]
        [SerializeField] private RectTransform _shadeArea;
        [Tooltip("Four images anchored and pivoted at their bottom left: below, above, left and right of the hole.")]
        [SerializeField] private RectTransform[] _shades = Array.Empty<RectTransform>();
        [SerializeField] private TutorialPointer _pointer;
        [SerializeField] private TutorialDialogueBox _dialogue;
        [Tooltip("Objects hidden until the tutorial reveals their feature.")]
        [SerializeField] private TutorialRevealable[] _revealables = Array.Empty<TutorialRevealable>();
        [Tooltip("Around the target, in canvas units: room for a fingertip.")]
        [SerializeField, Min(0f)] private float _holePadding = 24f;

        private const int Below = 0;
        private const int Above = 1;
        private const int Left = 2;
        private const int Right = 3;

        private Canvas _canvas;
        private Camera _canvasCamera;
        private InputPolicy _policy;
        private ITutorialTarget _allowed;
        private PointerGesture _gesture;
        private ITutorialTarget _pointerTarget;
        private ITutorialTarget _dragTo;
        private bool _isPointerWanted;
        private bool _isDialogueWanted;
        private bool _isContinueRequested;

        /// <summary>Shows each revealable whose feature is revealed and hides the rest.</summary>
        public void ApplyReveals(ITutorialProgress progress)
        {
            foreach (TutorialRevealable revealable in _revealables)
            {
                revealable.SetShown(progress.IsRevealed(revealable.Feature));
            }
        }

        public void SetInput(InputPolicy policy, ITutorialTarget allowed = null)
        {
            _policy = policy;
            _allowed = allowed;
            enabled = true;
        }

        public void ShowDialogue(DialogueLine line)
        {
            _isDialogueWanted = true;
            _isContinueRequested = false;
            _dialogue.Show(line, IsAtTop(line.Placement));
            enabled = true;
        }

        public void HideDialogue() => _isDialogueWanted = false;

        public bool ConsumeContinue()
        {
            bool isRequested = _isContinueRequested;
            _isContinueRequested = false;
            return isRequested;
        }

        public void ShowPointer(PointerGesture gesture, ITutorialTarget target, ITutorialTarget dragTo = null)
        {
            _isPointerWanted = true;
            _gesture = gesture;
            _pointerTarget = target;
            _dragTo = dragTo;
            enabled = true;
        }

        public void HidePointer() => _isPointerWanted = false;

        public void Reveal(string feature)
        {
            foreach (TutorialRevealable revealable in _revealables)
            {
                if (revealable.Feature == feature)
                {
                    revealable.Pop();
                }
            }
        }

        private void Awake()
        {
            _canvas = GetComponentInParent<Canvas>().rootCanvas;
            _canvasCamera = _canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : _canvas.worldCamera;
            _blocker.OnTapped += HandleTapped;
            _pointer.SetShown(false);
            _dialogue.Hide();
            Draw();
        }

        private void OnDestroy() => _blocker.OnTapped -= HandleTapped;

        private void LateUpdate()
        {
            if (!_isDialogueWanted && _dialogue.IsShown)
            {
                _dialogue.Hide();
            }

            Draw();

            // Asleep once there is nothing to show and nothing to hold back.
            enabled = _policy != InputPolicy.Free || _isPointerWanted || _isDialogueWanted;
        }

        private void Draw()
        {
            // A target that can't be shown lets everything through: the player must never be stuck behind the tutorial.
            Rect hole = default;
            bool hasHole = _policy == InputPolicy.TargetOnly && TryGetOnScreen(_allowed, out hole);
            bool isBlocking = _policy == InputPolicy.BlockAll || hasHole;
            hole = Padded(hole);
            _blocker.Configure(isBlocking, hasHole, hole);
            DrawShades(isBlocking, hasHole, hole);
            DrawPointer();
        }

        private void DrawPointer()
        {
            Rect from = default;
            Rect to = default;
            bool isShown = _isPointerWanted && TryGetOnScreen(_pointerTarget, out from) &&
                           (_gesture == PointerGesture.Tap || TryGetOnScreen(_dragTo, out to));
            _pointer.SetShown(isShown);
            if (isShown)
            {
                _pointer.Track(_gesture, ToWorld(from.center), ToWorld(to.center), Time.unscaledDeltaTime);
            }
        }

        // Four shades around the hole; with no hole, the one below covers everything.
        private void DrawShades(bool isBlocking, bool hasHole, Rect hole)
        {
            Vector2 size = _shadeArea.rect.size;
            Vector2 min = hasHole ? Vector2.Min(Vector2.Max(ToArea(hole.min), Vector2.zero), size) : new Vector2(0f, size.y);
            Vector2 max = hasHole ? Vector2.Min(Vector2.Max(ToArea(hole.max), Vector2.zero), size) : new Vector2(0f, size.y);
            SetShade(Below, isBlocking, Vector2.zero, new Vector2(size.x, min.y));
            SetShade(Above, isBlocking, new Vector2(0f, max.y), size);
            SetShade(Left, isBlocking, new Vector2(0f, min.y), new Vector2(min.x, max.y));
            SetShade(Right, isBlocking, new Vector2(max.x, min.y), new Vector2(size.x, max.y));
        }

        private void SetShade(int index, bool isShown, Vector2 from, Vector2 to)
        {
            RectTransform shade = _shades[index];
            if (shade.gameObject.activeSelf != isShown)
            {
                shade.gameObject.SetActive(isShown);
            }

            if (isShown)
            {
                shade.anchoredPosition = from;
                shade.sizeDelta = Vector2.Max(to - from, Vector2.zero);
            }
        }

        private void HandleTapped()
        {
            if (!_isDialogueWanted || !_dialogue.WaitsForTap)
            {
                return;
            }

            if (_dialogue.IsWriting)
            {
                _dialogue.FinishWriting();
            }
            else if (_dialogue.CanContinue)
            {
                _isContinueRequested = true;
            }
        }

        // Auto keeps the dialogue off what the step points at.
        private bool IsAtTop(DialoguePlacement placement)
        {
            if (placement != DialoguePlacement.Auto)
            {
                return placement == DialoguePlacement.Top;
            }

            ITutorialTarget focus = _isPointerWanted ? _pointerTarget : _policy == InputPolicy.TargetOnly ? _allowed : null;
            return focus != null && focus.TryGetScreenRect(out Rect rect) && rect.center.y < Screen.height * 0.5f;
        }

        private static bool TryGetOnScreen(ITutorialTarget target, out Rect rect)
        {
            rect = default;
            return target != null && target.TryGetScreenRect(out rect) && rect.Overlaps(new Rect(0f, 0f, Screen.width, Screen.height));
        }

        private Rect Padded(Rect rect)
        {
            float padding = _holePadding * _canvas.scaleFactor;
            return Rect.MinMaxRect(rect.xMin - padding, rect.yMin - padding, rect.xMax + padding, rect.yMax + padding);
        }

        // From screen pixels to the shade area, measured from its bottom left corner.
        private Vector2 ToArea(Vector2 screenPoint)
        {
            RectTransformUtility.ScreenPointToLocalPointInRectangle(_shadeArea, screenPoint, _canvasCamera, out Vector2 local);
            return local - _shadeArea.rect.min;
        }

        private Vector3 ToWorld(Vector2 screenPoint)
        {
            RectTransformUtility.ScreenPointToWorldPointInRectangle(_shadeArea, screenPoint, _canvasCamera, out Vector3 world);
            return world;
        }
    }
}
