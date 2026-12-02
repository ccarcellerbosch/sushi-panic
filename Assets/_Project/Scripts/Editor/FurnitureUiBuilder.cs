using SushiPanic.Domain.Catalogue;
using SushiPanic.Game.Dining;
using SushiPanic.Game.Feedback;
using SushiPanic.Game.Furniture;
using SushiPanic.Game.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using static SushiPanic.Editor.UiBuilder;

namespace SushiPanic.Editor
{
    /// <summary>
    /// Builds the furniture UI (spec §9): the Shop and Edit buttons of the HUD, the edit bar at the bottom and the
    /// shop panel. Layout in canvas units of the 1080 x 2400 reference resolution.
    /// </summary>
    internal static class FurnitureUiBuilder
    {
        private const float Margin = 24f;
        private const float PillWidth = 150f;
        private const float PillHeight = 120f;
        private const float ShopCardWidth = 940f;
        private const float ShopRowHeight = 170f;
        private const float ShopFirstRowY = -200f;

        /// <summary>The HUD buttons, side by side at the top left, opposite the coin counter and clear of the toasts.</summary>
        public readonly struct HudButtons
        {
            public HudButtons(Button shop, Button edit, Image editIcon, Sprite editSprite, Sprite doneSprite)
            {
                Shop = shop;
                Edit = edit;
                EditIcon = editIcon;
                EditSprite = editSprite;
                DoneSprite = doneSprite;
            }

            public Button Shop { get; }
            public Button Edit { get; }
            public Image EditIcon { get; }
            public Sprite EditSprite { get; }
            public Sprite DoneSprite { get; }
        }

        /// <summary>Square icon buttons, as in the M8 mockup: a shop on vermilion, a chair on wood.</summary>
        public static HudButtons BuildHudButtons(RectTransform parent)
        {
            Button shop = IconButton("Shop", parent, Vermilion, IconPainter.Shop(), out _);
            Place((RectTransform)shop.transform, new Vector2(0f, 1f), new Vector2(Margin + PillWidth * 0.5f, -Margin - PillHeight * 0.5f),
                new Vector2(PillWidth, PillHeight));

            Sprite chair = IconPainter.Chair();
            Button edit = IconButton("Edit", parent, Wood, chair, out Image editIcon);
            Place((RectTransform)edit.transform, new Vector2(0f, 1f), new Vector2(Margin * 2f + PillWidth * 1.5f, -Margin - PillHeight * 0.5f),
                new Vector2(PillWidth, PillHeight));
            return new HudButtons(shop, edit, editIcon, chair, IconPainter.Check());
        }

        /// <summary>
        /// The bar at the bottom while editing: a hint, or the selected piece with Rotate and Store. It sits above the
        /// band the debug HUD of development builds takes, so it covers the board's front rows, which nobody needs
        /// while arranging the room.
        /// </summary>
        public static EditModeView BuildEditBar(RectTransform parent, HudButtons hud)
        {
            RectTransform root = Rect("Edit Mode", parent);
            Stretch(root);

            RectTransform bar = Card("Bar", root, Paper);
            Place(bar, new Vector2(0.5f, 0f), new Vector2(0f, 350f), new Vector2(1000f, 200f));

            TMP_Text hint = Text("Hint", bar, 42f, Ink, FontStyles.Bold);
            hint.text = "Drag furniture to move it, tap to select it";
            hint.textWrappingMode = TextWrappingModes.Normal;
            Place(hint.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(900f, 160f));

            RectTransform selection = Rect("Selection", bar);
            Stretch(selection);
            TMP_Text selectionName = Text("Name", selection, 46f, Ink, FontStyles.Bold);
            selectionName.alignment = TextAlignmentOptions.MidlineLeft;
            Place(selectionName.rectTransform, new Vector2(0f, 0.5f), new Vector2(230f, 0f), new Vector2(400f, 100f));

            Button rotate = Button("Rotate", selection, Wood, out TMP_Text rotateLabel);
            rotateLabel.text = "Rotate";
            Place((RectTransform)rotate.transform, new Vector2(1f, 0.5f), new Vector2(-370f, 0f), new Vector2(230f, 130f));

            Button store = Button("Store", selection, Vermilion, out TMP_Text storeLabel);
            storeLabel.text = "Store";
            Place((RectTransform)store.transform, new Vector2(1f, 0.5f), new Vector2(-130f, 0f), new Vector2(230f, 130f));

            var view = root.gameObject.AddComponent<EditModeView>();
            SerializedFields.Set(view, "_toggle", hud.Edit);
            SerializedFields.Set(view, "_toggleIcon", hud.EditIcon);
            SerializedFields.Set(view, "_editIcon", hud.EditSprite);
            SerializedFields.Set(view, "_doneIcon", hud.DoneSprite);
            SerializedFields.Set(view, "_bar", bar.gameObject);
            SerializedFields.Set(view, "_hint", hint.gameObject);
            SerializedFields.Set(view, "_selection", selection.gameObject);
            SerializedFields.Set(view, "_selectionName", selectionName);
            SerializedFields.Set(view, "_rotate", rotate);
            SerializedFields.Set(view, "_store", store);
            bar.gameObject.SetActive(false);
            return view;
        }

        /// <summary>Edit mode needs the scene's world views, which are built after the UI.</summary>
        public static void WireEditMode(EditModeView view, FurnitureLayoutView layout, DiningFloor floor, DiningView dining,
            FurnitureCatalogue catalogue, MessageToastView toast, Camera camera)
        {
            SerializedFields.Set(view, "_camera", camera);
            SerializedFields.Set(view, "_layout", layout);
            SerializedFields.Set(view, "_floor", floor);
            SerializedFields.Set(view, "_dining", dining);
            SerializedFields.Set(view, "_catalogue", catalogue);
            SerializedFields.Set(view, "_toast", toast);
        }

        public static ShopPanelView BuildShopPanel(RectTransform parent, HudButtons hud, GameCatalogue rules, FurnitureCatalogue catalogue,
            EditModeView editMode, FeelConfig feel)
        {
            RectTransform root = Rect("Shop Panel", parent);
            Stretch(root);

            RectTransform panel = Rect("Panel", root);
            Stretch(panel);
            panel.gameObject.AddComponent<Image>().color = new Color(0.05f, 0.07f, 0.14f, 0.65f);

            int pieces = rules.Furniture.Count;
            float cardHeight = -ShopFirstRowY + pieces * (ShopRowHeight + 14f) + 60f;
            RectTransform card = Card("Card", panel, Paper);
            Place(card, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(ShopCardWidth, cardHeight));

            TMP_Text title = Text("Title", card, 60f, Ink, FontStyles.Bold);
            title.text = "Furniture";
            Place(title.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -80f), new Vector2(700f, 90f));

            Button close = Button("Close", card, Wood, out TMP_Text closeLabel);
            closeLabel.text = "X";
            Place((RectTransform)close.transform, new Vector2(1f, 1f), new Vector2(-70f, -70f), new Vector2(90f, 90f));

            var rows = new Object[pieces];
            for (int furniture = 0; furniture < pieces; furniture++)
            {
                rows[furniture] = BuildShopRow(card, rules.Furniture[furniture].Id, ShopFirstRowY - furniture * (ShopRowHeight + 14f));
            }

            var view = root.gameObject.AddComponent<ShopPanelView>();
            SerializedFields.Set(view, "_panel", panel.gameObject);
            SerializedFields.Set(view, "_open", hud.Shop);
            SerializedFields.Set(view, "_close", close);
            SerializedFields.Set(view, "_rows", rows);
            SerializedFields.Set(view, "_catalogue", catalogue);
            SerializedFields.Set(view, "_editMode", editMode);
            SerializedFields.Set(view, "_feel", feel);
            panel.gameObject.SetActive(false);
            return view;
        }

        private static ShopRowView BuildShopRow(RectTransform parent, string id, float y)
        {
            RectTransform row = Card(id, parent, new Color(1f, 1f, 1f, 0.55f));
            Place(row, new Vector2(0.5f, 1f), new Vector2(0f, y), new Vector2(ShopCardWidth - 80f, ShopRowHeight));

            TMP_Text name = Text("Name", row, 42f, Ink, FontStyles.Bold);
            name.alignment = TextAlignmentOptions.MidlineLeft;
            Place(name.rectTransform, new Vector2(0f, 0.5f), new Vector2(200f, 24f), new Vector2(340f, 64f));

            TMP_Text stock = Text("Stock", row, 30f, Wood, FontStyles.Italic);
            stock.alignment = TextAlignmentOptions.MidlineLeft;
            Place(stock.rectTransform, new Vector2(0f, 0.5f), new Vector2(200f, -30f), new Vector2(340f, 44f));

            Button place = Button("Place", row, Wood, out TMP_Text placeLabel);
            placeLabel.fontSize = 34f;
            Place((RectTransform)place.transform, new Vector2(1f, 0.5f), new Vector2(-320f, 0f), new Vector2(190f, 110f));

            Button buy = Button("Buy", row, Vermilion, out TMP_Text price);
            price.fontSize = 40f;
            Place((RectTransform)buy.transform, new Vector2(1f, 0.5f), new Vector2(-105f, 0f), new Vector2(190f, 110f));

            var view = row.gameObject.AddComponent<ShopRowView>();
            SerializedFields.Set(view, "_name", name);
            SerializedFields.Set(view, "_stock", stock);
            SerializedFields.Set(view, "_buy", buy);
            SerializedFields.Set(view, "_price", price);
            SerializedFields.Set(view, "_buyShake", Shake(buy));
            SerializedFields.Set(view, "_place", place);
            SerializedFields.Set(view, "_placeLabel", placeLabel);
            place.gameObject.SetActive(false);
            return view;
        }
    }
}
