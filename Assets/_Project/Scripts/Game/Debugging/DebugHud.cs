using SushiPanic.Game.Board;
using SushiPanic.Game.CameraControl;
using SushiPanic.Game.UI;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace SushiPanic.Game.Debugging
{
    /// <summary>
    /// Development-only overlay: frame rate, board cell size in millimetres (spec rule: ≥ 8 mm) and camera
    /// framing switches for the M2 A/B test. Built in code, so it needs no prefab and never ships in release builds.
    /// </summary>
    public sealed class DebugHud : MonoBehaviour
    {
        private const float RefreshInterval = 0.25f;
        private const float FallbackDpi = 160f;

        private static readonly Color PanelColor = new Color(0.05f, 0.06f, 0.1f, 0.72f);
        private static readonly Color ButtonColor = new Color(0.16f, 0.2f, 0.32f, 0.9f);

        private Camera _camera;
        private CameraRig _cameraRig;
        private BoardGrid _board;
        private Font _font;
        private Text _stats;

        private float _windowTime;
        private int _windowFrames;
        private float _worstFrame;

        public void Initialize(Camera camera, CameraRig cameraRig, BoardGrid board)
        {
            _camera = camera;
            _cameraRig = cameraRig;
            _board = board;
            _font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            BuildUi();
        }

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
            if (_windowTime < RefreshInterval)
            {
                return;
            }

            float dpi = Screen.dpi > 0f ? Screen.dpi : FallbackDpi;
            Vector2 cellPixels = BoardScreenMetrics.MeasureCellPixels(_camera, _board, new Vector2(Screen.width, Screen.height));
            float cellWidth = BoardScreenMetrics.PixelsToMillimetres(cellPixels.x, dpi);
            float cellHeight = BoardScreenMetrics.PixelsToMillimetres(cellPixels.y, dpi);

            _stats.text =
                $"{_windowFrames / _windowTime:0} fps · worst {_worstFrame * 1000f:0.0} ms\n" +
                $"Cell {cellWidth:0.0} × {cellHeight:0.0} mm\n" +
                $"{_cameraRig.FramingName} · zoom {_cameraRig.Size:0.0}";

            _windowTime = 0f;
            _windowFrames = 0;
            _worstFrame = 0f;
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

            RectTransform panel = CreateRect("Stats", safeArea);
            SetTopLeft(panel, new Vector2(24f, -24f), new Vector2(640f, 150f));
            var background = panel.gameObject.AddComponent<Image>();
            background.color = PanelColor;
            background.raycastTarget = false;

            _stats = CreateText(panel, 32, TextAnchor.MiddleLeft);
            Stretch(_stats.rectTransform, padding: 16f);

            float y = -192f;
            for (int i = 0; i < _cameraRig.FramingCount; i++)
            {
                int index = i;
                CreateButton(safeArea, _cameraRig.GetFramingName(i), new Vector2(24f, y), () => _cameraRig.SetFraming(index, animate: true));
                y -= 100f;
            }

            CreateButton(safeArea, "Reset view", new Vector2(24f, y), () => _cameraRig.ResetView(animate: true));
        }

        private void CreateButton(RectTransform parent, string label, Vector2 topLeft, UnityAction onClick)
        {
            RectTransform rect = CreateRect(label, parent);
            SetTopLeft(rect, topLeft, new Vector2(300f, 84f));

            var image = rect.gameObject.AddComponent<Image>();
            image.color = ButtonColor;

            var button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            button.onClick.AddListener(onClick);

            Text text = CreateText(rect, 30, TextAnchor.MiddleCenter);
            text.text = label;
            Stretch(text.rectTransform);
        }

        private Text CreateText(RectTransform parent, int fontSize, TextAnchor alignment)
        {
            RectTransform rect = CreateRect("Text", parent);
            var text = rect.gameObject.AddComponent<Text>();
            text.font = _font;
            text.fontSize = fontSize;
            text.alignment = alignment;
            text.color = Color.white;
            text.raycastTarget = false;
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            text.verticalOverflow = VerticalWrapMode.Overflow;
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

        private static void SetTopLeft(RectTransform rect, Vector2 position, Vector2 size)
        {
            rect.anchorMin = new Vector2(0f, 1f);
            rect.anchorMax = new Vector2(0f, 1f);
            rect.pivot = new Vector2(0f, 1f);
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
        }
    }
}
