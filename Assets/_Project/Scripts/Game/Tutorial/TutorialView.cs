using SushiPanic.Domain.Services;
using SushiPanic.Domain.Tutorial;
using SushiPanic.Game.Board;
using SushiPanic.Game.Dining;
using TMPro;
using UnityEngine;

namespace SushiPanic.Game.Tutorial
{
    /// <summary>
    /// Shows the tutorial's next beat (spec §8): a hint card and a paw that points where to act. It shows only while
    /// the beat can be done (<see cref="ITutorialService.IsReady"/>), so it never asks for the impossible. For the merge,
    /// the paw slides from one dish to its twin. Sleeps (disables Update) once the tutorial is done.
    /// </summary>
    public sealed class TutorialView : MonoBehaviour
    {
        private const string CookHint = "Tap the sushi counter to cook";
        private const string MergeHint = "Drag a dish onto the same dish to merge them";
        private const string ServeHint = "The order is ready: tap its bubble to serve it";
        private const string UpgradeHint = "Tap + to upgrade your counter";
        private const string DecorateHint = "Treat your restaurant: buy a decoration in the shop";

        [SerializeField] private GameObject _hint;
        [SerializeField] private TMP_Text _hintText;
        [SerializeField] private RectTransform _pointer;

        [Header("Targets")]
        [SerializeField] private Camera _camera;
        [SerializeField] private BoardGrid _board;
        [SerializeField] private DiningView _dining;
        [Tooltip("The sushi counter, to cook.")]
        [SerializeField] private Transform _cookTarget;
        [Tooltip("The sushi counter's + sign, to upgrade.")]
        [SerializeField] private Transform _upgradeTarget;
        [SerializeField] private RectTransform _shopButton;

        [Header("Pointer")]
        [Tooltip("The paw sits this far below and right of its target, in canvas units, so it doesn't hide it.")]
        [SerializeField] private Vector2 _pointerOffset = new Vector2(40f, -50f);
        [SerializeField, Min(0.1f)] private float _bobSeconds = 0.9f;
        [Tooltip("In canvas units.")]
        [SerializeField, Min(0f)] private float _bobPixels = 18f;
        [Tooltip("One slide from a dish to its twin, then a short pause.")]
        [SerializeField, Min(0.1f)] private float _dragSeconds = 1.4f;

        private readonly LazyService<ITutorialService> _tutorial = new LazyService<ITutorialService>();

        private void Awake()
        {
            _tutorial.Value.OnStepChanged += HandleStepChanged;
            HandleStepChanged(_tutorial.Value.Current);
        }

        private void OnDestroy()
        {
            if (_tutorial.IsResolved)
            {
                _tutorial.Value.OnStepChanged -= HandleStepChanged;
            }
        }

        private void HandleStepChanged(TutorialStep step)
        {
            _hintText.text = HintFor(step);
            enabled = step != TutorialStep.Done;
            if (!enabled)
            {
                Show(false);
            }
        }

        private void Update()
        {
            ITutorialService tutorial = _tutorial.Value;
            bool isReady = tutorial.IsReady;
            Show(isReady);
            if (isReady)
            {
                _pointer.position = PointerPosition(tutorial);
            }
        }

        private Vector3 PointerPosition(ITutorialService tutorial)
        {
            switch (tutorial.Current)
            {
                case TutorialStep.Cook:
                    return Bob(OnScreen(_cookTarget.position + Vector3.up));
                case TutorialStep.Merge:
                    tutorial.TryGetMergePair(out int from, out int into);
                    return Slide(OnScreen(_board.GetCellCenter(from)), OnScreen(_board.GetCellCenter(into)));
                case TutorialStep.Serve:
                    tutorial.TryGetServableTable(out int table);
                    return Bob(OnScreen(_dining.BubblePosition(table)));
                case TutorialStep.Upgrade:
                    return Bob(OnScreen(_upgradeTarget.position));
                default:
                    // The overlay canvas lays its elements out in screen pixels.
                    return Bob(_shopButton.position);
            }
        }

        private Vector3 OnScreen(Vector3 world) => _camera.WorldToScreenPoint(world);

        private Vector3 Bob(Vector3 target)
        {
            float bob = Mathf.Abs(Mathf.Sin(Time.unscaledTime * Mathf.PI / _bobSeconds)) * _bobPixels;
            return target + Offset() + Vector3.up * (bob * CanvasScale);
        }

        // Most of the cycle slides, eased; the rest rests on the twin, as a finger would.
        private Vector3 Slide(Vector3 from, Vector3 to)
        {
            float cycle = Time.unscaledTime % _dragSeconds / _dragSeconds;
            float progress = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(cycle / 0.75f));
            return Vector3.Lerp(from, to, progress) + Offset();
        }

        // Canvas units become screen pixels through the canvas scale, so the paw keeps its place on any screen.
        private float CanvasScale => _pointer.lossyScale.x;

        private Vector3 Offset() => (Vector3)(_pointerOffset * CanvasScale);

        private void Show(bool isShown)
        {
            if (_hint.activeSelf != isShown)
            {
                _hint.SetActive(isShown);
                _pointer.gameObject.SetActive(isShown);
            }
        }

        private static string HintFor(TutorialStep step)
        {
            switch (step)
            {
                case TutorialStep.Cook:
                    return CookHint;
                case TutorialStep.Merge:
                    return MergeHint;
                case TutorialStep.Serve:
                    return ServeHint;
                case TutorialStep.Upgrade:
                    return UpgradeHint;
                case TutorialStep.Decorate:
                    return DecorateHint;
                default:
                    return string.Empty;
            }
        }
    }
}
