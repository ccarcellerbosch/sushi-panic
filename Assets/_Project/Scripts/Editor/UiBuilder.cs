using SushiPanic.Game.Dishes;
using SushiPanic.Game.Feedback;
using SushiPanic.Game.UI;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace SushiPanic.Editor
{
    /// <summary>
    /// Builds the game's screen-space UI: the gate prompt and the sale undo toast. Warm paper cards with rounded
    /// corners, as in spec §11; the art pass restyles them without touching the views.
    /// </summary>
    internal static class UiBuilder
    {
        private static readonly Vector2 ReferenceResolution = new Vector2(1080f, 2400f);
        private static readonly Color Backdrop = new Color(0.05f, 0.07f, 0.14f, 0.65f);
        internal static readonly Color Paper = new Color32(247, 236, 214, 255);
        internal static readonly Color Ink = new Color32(74, 44, 32, 255);
        internal static readonly Color Vermilion = new Color32(217, 71, 58, 255);
        internal static readonly Color Wood = new Color32(150, 112, 84, 255);
        internal static readonly Color Mustard = new Color32(232, 178, 58, 255);

        // Built-in rounded sprite; a lower multiplier makes the corners rounder.
        private const string RoundedSpritePath = "UI/Skin/UISprite.psd";
        private const float CornerMultiplier = 0.3f;
        private const float IconPadding = 14f;

        /// <summary>Creates the canvas and returns its safe-area child, where every element goes.</summary>
        public static RectTransform CreateCanvas()
        {
            var canvasObject = new GameObject("UI", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            var canvas = canvasObject.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 10;

            var scaler = canvasObject.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = ReferenceResolution;
            scaler.matchWidthOrHeight = 0f;

            RectTransform safeArea = Rect("Safe Area", canvasObject.transform);
            Stretch(safeArea);
            safeArea.gameObject.AddComponent<SafeAreaFitter>();
            return safeArea;
        }

        public static GatePromptView BuildGatePrompt(RectTransform parent, DishCatalogue dishes, FeelConfig feel)
        {
            RectTransform root = Rect("Gate Prompt", parent);
            Stretch(root);

            // The panel is what opens and closes; its backdrop takes every touch while it is open.
            RectTransform panel = Rect("Panel", root);
            Stretch(panel);
            panel.gameObject.AddComponent<Image>().color = Backdrop;

            RectTransform card = Card("Card", panel, Paper);
            Place(card, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(880f, 660f));

            TMP_Text title = Text("Title", card, 64f, Ink, FontStyles.Bold);
            Place(title.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -90f), new Vector2(800f, 100f));

            TMP_Text body = Text("Body", card, 40f, Ink, FontStyles.Normal);
            body.textWrappingMode = TextWrappingModes.Normal;
            Place(body.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -240f), new Vector2(760f, 170f));

            TMP_Text coins = Text("Coins", card, 34f, Wood, FontStyles.Italic);
            Place(coins.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -375f), new Vector2(760f, 60f));

            Button cancel = Button("Not Now", card, Wood, out TMP_Text cancelLabel);
            cancelLabel.text = "Not now";
            Place((RectTransform)cancel.transform, new Vector2(0.5f, 0f), new Vector2(-200f, 110f), new Vector2(340f, 130f));

            Button buy = Button("Buy", card, Vermilion, out TMP_Text price);
            Place((RectTransform)buy.transform, new Vector2(0.5f, 0f), new Vector2(200f, 110f), new Vector2(340f, 130f));
            ButtonShake buyShake = Shake(buy);

            var view = root.gameObject.AddComponent<GatePromptView>();
            SerializedFields.Set(view, "_panel", panel.gameObject);
            SerializedFields.Set(view, "_title", title);
            SerializedFields.Set(view, "_body", body);
            SerializedFields.Set(view, "_price", price);
            SerializedFields.Set(view, "_coins", coins);
            SerializedFields.Set(view, "_buy", buy);
            SerializedFields.Set(view, "_buyShake", buyShake);
            SerializedFields.Set(view, "_cancel", cancel);
            SerializedFields.Set(view, "_dishes", dishes);
            SerializedFields.Set(view, "_feel", feel);
            panel.gameObject.SetActive(false);
            return view;
        }

        /// <summary>The "New dish!" banner (spec §4): the dish, its name and its bonus, under the toasts.</summary>
        public static NewDishBannerView BuildNewDishBanner(RectTransform parent, DishCatalogue dishes, FeelConfig feel, VfxPlayer vfx, Camera camera)
        {
            RectTransform root = Rect("New Dish Banner", parent);
            Stretch(root);

            RectTransform panel = Card("Panel", root, Mustard);
            Place(panel, new Vector2(0.5f, 1f), new Vector2(0f, -580f), new Vector2(760f, 170f));

            RectTransform icon = Card("Icon", panel, Paper);
            Place(icon, new Vector2(0f, 0.5f), new Vector2(95f, 0f), new Vector2(120f, 120f));
            TMP_Text iconLevel = Text("Level", icon, 50f, Ink, FontStyles.Bold);
            Stretch(iconLevel.rectTransform);

            TMP_Text title = Text("Title", panel, 36f, Ink, FontStyles.Bold);
            title.text = "New dish!";
            title.alignment = TextAlignmentOptions.MidlineLeft;
            Place(title.rectTransform, new Vector2(0f, 0.5f), new Vector2(380f, 38f), new Vector2(380f, 50f));

            TMP_Text dishName = Text("Dish", panel, 44f, Ink, FontStyles.Bold);
            dishName.alignment = TextAlignmentOptions.MidlineLeft;
            Place(dishName.rectTransform, new Vector2(0f, 0.5f), new Vector2(380f, -22f), new Vector2(380f, 64f));

            TMP_Text bonus = Text("Bonus", panel, 48f, Vermilion, FontStyles.Bold);
            bonus.alignment = TextAlignmentOptions.MidlineRight;
            Place(bonus.rectTransform, new Vector2(1f, 0.5f), new Vector2(-90f, 0f), new Vector2(150f, 80f));

            var view = root.gameObject.AddComponent<NewDishBannerView>();
            SerializedFields.Set(view, "_panel", panel);
            SerializedFields.Set(view, "_dishName", dishName);
            SerializedFields.Set(view, "_bonus", bonus);
            SerializedFields.Set(view, "_icon", icon.GetComponent<Image>());
            SerializedFields.Set(view, "_iconLevel", iconLevel);
            SerializedFields.Set(view, "_dishes", dishes);
            SerializedFields.Set(view, "_feel", feel);
            SerializedFields.Set(view, "_vfx", vfx);
            SerializedFields.Set(view, "_camera", camera);
            panel.gameObject.SetActive(false);
            return view;
        }

        /// <summary>A one-line message under the coin counter, such as "Some dishes are missing!".</summary>
        public static MessageToastView BuildMessageToast(RectTransform parent)
        {
            RectTransform root = Rect("Message Toast", parent);
            Stretch(root);

            RectTransform panel = Card("Panel", root, Ink);
            Place(panel, new Vector2(0.5f, 1f), new Vector2(0f, -240f), new Vector2(760f, 110f));

            TMP_Text message = Text("Message", panel, 42f, Paper, FontStyles.Bold);
            Stretch(message.rectTransform);

            var view = root.gameObject.AddComponent<MessageToastView>();
            SerializedFields.Set(view, "_panel", panel.gameObject);
            SerializedFields.Set(view, "_message", message);
            panel.gameObject.SetActive(false);
            return view;
        }

        public static UndoToastView BuildUndoToast(RectTransform parent)
        {
            RectTransform root = Rect("Undo Toast", parent);
            Stretch(root);

            // Under the HUD: the board fills the bottom of the screen, where a toast would hide the front row.
            RectTransform panel = Card("Panel", root, Paper);
            Place(panel, new Vector2(0.5f, 1f), new Vector2(0f, -400f), new Vector2(720f, 150f));

            TMP_Text message = Text("Message", panel, 40f, Ink, FontStyles.Bold);
            message.alignment = TextAlignmentOptions.MidlineLeft;
            Place(message.rectTransform, new Vector2(0f, 0.5f), new Vector2(250f, 6f), new Vector2(440f, 100f));

            Button undo = Button("Undo", panel, Vermilion, out TMP_Text undoLabel);
            undoLabel.text = "Undo";
            Place((RectTransform)undo.transform, new Vector2(1f, 0.5f), new Vector2(-130f, 6f), new Vector2(220f, 100f));

            RectTransform track = Rect("Time Track", panel);
            Place(track, new Vector2(0.5f, 0f), new Vector2(0f, 14f), new Vector2(660f, 10f));
            track.gameObject.AddComponent<Image>().color = new Color(Wood.r, Wood.g, Wood.b, 0.35f);

            RectTransform timeLeft = Rect("Time Left", track);
            Stretch(timeLeft);
            timeLeft.gameObject.AddComponent<Image>().color = Mustard;

            var view = root.gameObject.AddComponent<UndoToastView>();
            SerializedFields.Set(view, "_panel", panel.gameObject);
            SerializedFields.Set(view, "_message", message);
            SerializedFields.Set(view, "_undo", undo);
            SerializedFields.Set(view, "_timeLeft", timeLeft);
            panel.gameObject.SetActive(false);
            return view;
        }

        internal static RectTransform Card(string name, Transform parent, Color color)
        {
            RectTransform rect = Rect(name, parent);
            Image image = rect.gameObject.AddComponent<Image>();
            image.sprite = AssetDatabase.GetBuiltinExtraResource<Sprite>(RoundedSpritePath);
            image.type = Image.Type.Sliced;
            image.pixelsPerUnitMultiplier = CornerMultiplier;
            image.color = color;
            return rect;
        }

        internal static Button Button(string name, Transform parent, Color color, out TMP_Text label)
        {
            RectTransform rect = Card(name, parent, color);
            var button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = rect.GetComponent<Image>();

            label = Text("Label", rect, 46f, Color.white, FontStyles.Bold);
            Stretch(label.rectTransform);
            return button;
        }

        internal static Button IconButton(string name, Transform parent, Color color, Sprite sprite, out Image icon)
        {
            RectTransform rect = Card(name, parent, color);
            var button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = rect.GetComponent<Image>();

            RectTransform iconRect = Rect("Icon", rect);
            Stretch(iconRect);
            iconRect.offsetMin = new Vector2(IconPadding, IconPadding);
            iconRect.offsetMax = new Vector2(-IconPadding, -IconPadding);
            icon = iconRect.gameObject.AddComponent<Image>();
            icon.sprite = sprite;
            icon.preserveAspect = true;
            icon.raycastTarget = false;
            return button;
        }

        internal static ButtonShake Shake(Button button)
        {
            var shake = button.gameObject.AddComponent<ButtonShake>();
            SerializedFields.Set(shake, "_target", button.transform);
            return shake;
        }

        internal static TMP_Text Text(string name, Transform parent, float size, Color color, FontStyles style)
        {
            RectTransform rect = Rect(name, parent);
            var text = rect.gameObject.AddComponent<TextMeshProUGUI>();
            text.fontSize = size;
            text.color = color;
            text.fontStyle = style;
            text.alignment = TextAlignmentOptions.Center;
            text.textWrappingMode = TextWrappingModes.NoWrap;
            text.raycastTarget = false;
            return text;
        }

        internal static RectTransform Rect(string name, Transform parent)
        {
            var rect = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
            rect.SetParent(parent, false);
            return rect;
        }

        internal static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }

        /// <summary>Anchors and pivots at the same point of the parent, then offsets and sizes from there.</summary>
        internal static void Place(RectTransform rect, Vector2 anchor, Vector2 position, Vector2 size)
        {
            rect.anchorMin = anchor;
            rect.anchorMax = anchor;
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
        }
    }
}
