using SushiPanic.Game.Board;
using SushiPanic.Game.Dining;
using SushiPanic.Game.Tutorial;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using static SushiPanic.Editor.UiBuilder;

namespace SushiPanic.Editor
{
    /// <summary>
    /// Builds the tutorial's hint card and its pointing paw (spec §8). Above the toasts and the banner, below the
    /// panels, whose backdrops cover it while they are open. Layout in canvas units of the 1080 x 2400 reference.
    /// </summary>
    internal static class TutorialUiBuilder
    {
        private static readonly Vector2 PointerSize = new Vector2(150f, 150f);

        public static TutorialView Build(RectTransform parent)
        {
            RectTransform root = Rect("Tutorial", parent);
            Stretch(root);

            // Paper, unlike the ink of the toasts, so a hint never reads as an error.
            RectTransform hint = Card("Hint", root, Paper);
            Place(hint, new Vector2(0.5f, 1f), new Vector2(0f, -420f), new Vector2(900f, 130f));
            TMP_Text text = Text("Text", hint, 40f, Ink, FontStyles.Bold);
            text.textWrappingMode = TextWrappingModes.Normal;
            Place(text.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(840f, 120f));

            RectTransform pointer = Rect("Pointer", root);
            Place(pointer, new Vector2(0.5f, 0.5f), Vector2.zero, PointerSize);
            var image = pointer.gameObject.AddComponent<Image>();
            image.sprite = IconPainter.Pointer();
            image.preserveAspect = true;
            image.raycastTarget = false;

            var view = root.gameObject.AddComponent<TutorialView>();
            SerializedFields.Set(view, "_hint", hint.gameObject);
            SerializedFields.Set(view, "_hintText", text);
            SerializedFields.Set(view, "_pointer", pointer);
            hint.gameObject.SetActive(false);
            pointer.gameObject.SetActive(false);
            return view;
        }

        /// <summary>The world it points at is built after the UI.</summary>
        public static void Wire(TutorialView view, Camera camera, BoardGrid board, DiningView dining, Transform cookTarget,
            Transform upgradeTarget, RectTransform shopButton)
        {
            SerializedFields.Set(view, "_camera", camera);
            SerializedFields.Set(view, "_board", board);
            SerializedFields.Set(view, "_dining", dining);
            SerializedFields.Set(view, "_cookTarget", cookTarget);
            SerializedFields.Set(view, "_upgradeTarget", upgradeTarget);
            SerializedFields.Set(view, "_shopButton", shopButton);
        }
    }
}
