using UnityEngine;

namespace SushiPanic.Game.UI
{
    /// <summary>Keeps a full-screen RectTransform inside <see cref="Screen.safeArea"/> (notches, punch-hole cameras).</summary>
    [RequireComponent(typeof(RectTransform))]
    public sealed class SafeAreaFitter : MonoBehaviour
    {
        private RectTransform _rect;
        private Rect _appliedArea;
        private Vector2Int _appliedScreen;

        private void Awake()
        {
            _rect = (RectTransform)transform;
            Apply();
        }

        private void Update()
        {
            if (Screen.safeArea != _appliedArea || Screen.width != _appliedScreen.x || Screen.height != _appliedScreen.y)
            {
                Apply();
            }
        }

        private void Apply()
        {
            _appliedArea = Screen.safeArea;
            _appliedScreen = new Vector2Int(Screen.width, Screen.height);
            if (Screen.width <= 0 || Screen.height <= 0)
            {
                return;
            }

            _rect.anchorMin = new Vector2(_appliedArea.xMin / Screen.width, _appliedArea.yMin / Screen.height);
            _rect.anchorMax = new Vector2(_appliedArea.xMax / Screen.width, _appliedArea.yMax / Screen.height);
            _rect.offsetMin = Vector2.zero;
            _rect.offsetMax = Vector2.zero;
        }
    }
}
