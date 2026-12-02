using SushiPanic.Domain.Economy;
using SushiPanic.Domain.Services;
using SushiPanic.Game.Board;
using SushiPanic.Game.CameraControl;
using SushiPanic.Game.Feedback;
using SushiPanic.Game.Platform;
using SushiPanic.Game.Save;
using SushiPanic.Game.UI;
using TMPro;
using Unity.Profiling;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace SushiPanic.Game.Debugging
{
    /// <summary>
    /// Development-only overlay: frame rate, managed allocations per frame, board cell size in millimetres on this
    /// screen and coins, plus a camera reset, a coin cheat and a new game. Built in code, so it needs no prefab and
    /// never ships in release builds. It allocates nothing per frame itself, so the GC line shows only the game's.
    /// </summary>
    public sealed class DebugHud : MonoBehaviour
    {
        private const string JuiceOnLabel = "Juice: on";
        private const string JuiceOffLabel = "Juice: off";
        private const float RefreshIntervalSeconds = 0.25f;
        private const int CheatCoins = 100;
        private const string StatsFormat =
            "{0} fps  |  worst {1:0.0} ms\nGC {2} B/frame (worst)\nCell {3:0.0} x {4:0.0} mm  |  zoom {5:0.0}\nCoins {6}";

        private static readonly Color PanelColor = new Color(0.05f, 0.06f, 0.1f, 0.72f);
        private static readonly Color ButtonColor = new Color(0.16f, 0.2f, 0.32f, 0.9f);

        private readonly LazyService<IWalletService> _wallet = new LazyService<IWalletService>();

        private Camera _camera;
        private CameraRig _cameraRig;
        private BoardGrid _board;
        private AutosaveDriver _autosave;
        private FeedbackDirector _feedback;
        private TMP_Text _juiceLabel;
        private TMP_Text _stats;
        private ProfilerRecorder _gcAllocated;

        private float _windowTime;
        private int _windowFrames;
        private float _worstFrame;
        private long _worstAllocatedBytes;

        public void Initialize(Camera camera, CameraRig cameraRig, BoardGrid board, AutosaveDriver autosave, FeedbackDirector feedback)
        {
            _camera = camera;
            _cameraRig = cameraRig;
            _board = board;
            _autosave = autosave;
            _feedback = feedback;
            _gcAllocated = ProfilerRecorder.StartNew(ProfilerCategory.Memory, "GC Allocated In Frame");
            BuildUi();
        }

        private void OnDestroy() => _gcAllocated.Dispose();

        private void Update()
        {
            if (_stats == null)
            {
                return;
            }

            float deltaTime = Time.unscaledDeltaTime;
            _windowTime += deltaTime;
            _windowFrames++;
            _worstFrame = Mathf.Max(_worstFrame, deltaTime);
            if (_gcAllocated.Valid)
            {
                _worstAllocatedBytes = System.Math.Max(_worstAllocatedBytes, _gcAllocated.LastValue);
            }

            if (_windowTime < RefreshIntervalSeconds)
            {
                return;
            }

            float dpi = ScreenDensity.Dpi;
            Vector2 cellPixels = BoardScreenMetrics.MeasureCellPixels(_camera, _board, new Vector2(Screen.width, Screen.height));
            _stats.SetText(StatsFormat,
                _windowFrames / _windowTime,
                _worstFrame * 1000f,
                _worstAllocatedBytes,
                ScreenDensity.PixelsToMillimetres(cellPixels.x, dpi),
                ScreenDensity.PixelsToMillimetres(cellPixels.y, dpi),
                _cameraRig.Size,
                _wallet.Value.Coins);

            _windowTime = 0f;
            _windowFrames = 0;
            _worstFrame = 0f;
            _worstAllocatedBytes = 0;
        }

        private void BuildUi()
        {
            var canvasObject = new GameObject("Debug Canvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasObject.transform.SetParent(transform, false);

            var canvas = canvasObject.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 1000;

            var scaler = canvasObject.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080f, 2400f);
            scaler.matchWidthOrHeight = 0f;

            RectTransform safeArea = CreateRect("Safe Area", canvasObject.transform);
            Stretch(safeArea);
            safeArea.gameObject.AddComponent<SafeAreaFitter>();

            // At the bottom, under the board, so it never covers the HUD and the order cards at the top.
            RectTransform panel = CreateRect("Stats", safeArea);
            SetBottomLeft(panel, new Vector2(24f, 24f), new Vector2(700f, 200f));
            var background = panel.gameObject.AddComponent<Image>();
            background.color = PanelColor;
            background.raycastTarget = false;

            _stats = CreateText(panel, 30f, TextAlignmentOptions.Left);
            Stretch(_stats.rectTransform, padding: 16f);

            CreateButton(safeArea, "Reset view", new Vector2(744f, 164f), ResetCamera);
            CreateButton(safeArea, "+100 coins", new Vector2(744f, 94f), AddCoins);
            CreateButton(safeArea, "New game", new Vector2(744f, 24f), StartNewGame);

            // The juice toggle of spec §12, for the before/after video.
            _juiceLabel = CreateButton(safeArea, JuiceOnLabel, new Vector2(744f, 234f), ToggleJuice);
        }

        private void ResetCamera() => _cameraRig.ResetView(animate: true);

        private void AddCoins() => _wallet.Value.Add(CheatCoins);

        private void StartNewGame() => _autosave.DeleteSaveAndRestart();

        private void ToggleJuice()
        {
            _feedback.IsJuiceOn = !_feedback.IsJuiceOn;
            _juiceLabel.text = _feedback.IsJuiceOn ? JuiceOnLabel : JuiceOffLabel;
        }

        private static TMP_Text CreateButton(RectTransform parent, string label, Vector2 bottomLeft, UnityAction onClick)
        {
            RectTransform rect = CreateRect(label, parent);
            SetBottomLeft(rect, bottomLeft, new Vector2(300f, 60f));

            var image = rect.gameObject.AddComponent<Image>();
            image.color = ButtonColor;

            var button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            button.onClick.AddListener(onClick);

            TMP_Text text = CreateText(rect, 26f, TextAlignmentOptions.Center);
            text.text = label;
            Stretch(text.rectTransform);
            return text;
        }

        private static TMP_Text CreateText(RectTransform parent, float fontSize, TextAlignmentOptions alignment)
        {
            RectTransform rect = CreateRect("Text", parent);
            var text = rect.gameObject.AddComponent<TextMeshProUGUI>();
            text.fontSize = fontSize;
            text.alignment = alignment;
            text.color = Color.white;
            text.raycastTarget = false;
            text.textWrappingMode = TextWrappingModes.NoWrap;
            return text;
        }

        private static RectTransform CreateRect(string name, Transform parent)
        {
            var rect = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
            rect.SetParent(parent, false);
            return rect;
        }

        private static void Stretch(RectTransform rect, float padding = 0f)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = new Vector2(padding, padding);
            rect.offsetMax = new Vector2(-padding, -padding);
        }

        private static void SetBottomLeft(RectTransform rect, Vector2 position, Vector2 size)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.zero;
            rect.pivot = Vector2.zero;
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
        }
    }
}
