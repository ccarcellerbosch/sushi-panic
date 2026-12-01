using SushiPanic.Domain.Catalogue;
using SushiPanic.Game.Dishes;
using SushiPanic.Game.Feedback;
using SushiPanic.Game.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using static SushiPanic.Editor.UiBuilder;

namespace SushiPanic.Editor
{
    /// <summary>
    /// Builds the station panel (spec §5 and §6): unlock, four upgrade rows, the next ingredient and the chain's menu.
    /// Layout in canvas units of the 1080 x 2400 reference resolution.
    /// </summary>
    internal static class StationPanelBuilder
    {
        private const float CardWidth = 940f;
        private const float CardHeight = 1400f;
        private const float RowHeight = 118f;
        private const float FirstRowY = -250f;
        private const int MenuColumns = 5;
        private const int MenuChips = 15;
        private const float ChipSize = 118f;
        private const float ChipSpacing = 142f;

        private static readonly string[] UpgradeNames = { "Speed", "Capacity", "Quantity", "Quality" };

        public static StationPanelView Build(RectTransform parent, DishCatalogue dishes, FeelConfig feel)
        {
            RectTransform root = Rect("Station Panel", parent);
            Stretch(root);

            RectTransform panel = Rect("Panel", root);
            Stretch(panel);
            panel.gameObject.AddComponent<Image>().color = new Color(0.05f, 0.07f, 0.14f, 0.65f);

            RectTransform card = Card("Card", panel, Paper);
            Place(card, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(CardWidth, CardHeight));

            TMP_Text title = Text("Title", card, 60f, Ink, FontStyles.Bold);
            Place(title.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -70f), new Vector2(700f, 90f));
            TMP_Text charges = Text("Charges", card, 36f, Wood, FontStyles.Italic);
            Place(charges.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -140f), new Vector2(700f, 50f));

            Button close = Button("Close", card, Wood, out TMP_Text closeLabel);
            closeLabel.text = "X";
            Place((RectTransform)close.transform, new Vector2(1f, 1f), new Vector2(-70f, -70f), new Vector2(90f, 90f));

            // Locked: one big button.
            RectTransform locked = Rect("Locked", card);
            Stretch(locked);
            Button unlock = Button("Unlock", locked, Vermilion, out TMP_Text unlockLabel);
            Place((RectTransform)unlock.transform, new Vector2(0.5f, 1f), new Vector2(0f, -420f), new Vector2(620f, 150f));
            ButtonShake unlockShake = Shake(unlock);

            // Open: the upgrades and the next ingredient.
            RectTransform open = Rect("Open", card);
            Stretch(open);
            var rows = new Object[UpgradeNames.Length];
            for (int row = 0; row < UpgradeNames.Length; row++)
            {
                rows[row] = BuildRow(open, (UpgradeKind)row, FirstRowY - row * (RowHeight + 12f));
            }

            Button ingredient = Button("Ingredient", open, Vermilion, out TMP_Text ingredientLabel);
            ingredientLabel.fontSize = 38f;
            Place((RectTransform)ingredient.transform, new Vector2(0.5f, 1f), new Vector2(0f, FirstRowY - 4 * (RowHeight + 12f) - 20f),
                new Vector2(800f, 110f));
            ButtonShake ingredientShake = Shake(ingredient);

            // The menu: one chip per dish of the chain.
            float menuTop = FirstRowY - 4 * (RowHeight + 12f) - 140f;
            TMP_Text menuTitle = Text("Menu Title", card, 38f, Ink, FontStyles.Bold);
            menuTitle.text = "Menu";
            Place(menuTitle.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, menuTop), new Vector2(700f, 60f));

            var chips = new Object[MenuChips];
            var levels = new Object[MenuChips];
            for (int chip = 0; chip < MenuChips; chip++)
            {
                int column = chip % MenuColumns;
                int line = chip / MenuColumns;
                RectTransform chipRect = Card($"Dish {chip + 1}", card, Mustard);
                Place(chipRect, new Vector2(0.5f, 1f),
                    new Vector2((column - (MenuColumns - 1) * 0.5f) * ChipSpacing, menuTop - 100f - line * ChipSpacing),
                    new Vector2(ChipSize, ChipSize));
                TMP_Text level = Text("Level", chipRect, 42f, Ink, FontStyles.Bold);
                Stretch(level.rectTransform);
                chips[chip] = chipRect.GetComponent<Image>();
                levels[chip] = level;
            }

            var view = root.gameObject.AddComponent<StationPanelView>();
            SerializedFields.Set(view, "_panel", panel.gameObject);
            SerializedFields.Set(view, "_title", title);
            SerializedFields.Set(view, "_charges", charges);
            SerializedFields.Set(view, "_close", close);
            SerializedFields.Set(view, "_lockedSection", locked.gameObject);
            SerializedFields.Set(view, "_unlock", unlock);
            SerializedFields.Set(view, "_unlockLabel", unlockLabel);
            SerializedFields.Set(view, "_unlockShake", unlockShake);
            SerializedFields.Set(view, "_openSection", open.gameObject);
            SerializedFields.Set(view, "_upgrades", rows);
            SerializedFields.Set(view, "_ingredient", ingredient);
            SerializedFields.Set(view, "_ingredientLabel", ingredientLabel);
            SerializedFields.Set(view, "_ingredientShake", ingredientShake);
            SerializedFields.Set(view, "_menuChips", chips);
            SerializedFields.Set(view, "_menuLevels", levels);
            SerializedFields.Set(view, "_dishes", dishes);
            SerializedFields.Set(view, "_feel", feel);
            panel.gameObject.SetActive(false);
            return view;
        }

        private static UpgradeRowView BuildRow(RectTransform parent, UpgradeKind kind, float y)
        {
            RectTransform row = Card(UpgradeNames[(int)kind], parent, new Color(1f, 1f, 1f, 0.55f));
            Place(row, new Vector2(0.5f, 1f), new Vector2(0f, y), new Vector2(CardWidth - 80f, RowHeight));

            TMP_Text name = Text("Name", row, 38f, Ink, FontStyles.Bold);
            name.alignment = TextAlignmentOptions.MidlineLeft;
            name.text = UpgradeNames[(int)kind];
            Place(name.rectTransform, new Vector2(0f, 0.5f), new Vector2(120f, 18f), new Vector2(200f, 60f));

            TMP_Text level = Text("Level", row, 30f, Wood, FontStyles.Bold);
            level.alignment = TextAlignmentOptions.MidlineLeft;
            Place(level.rectTransform, new Vector2(0f, 0.5f), new Vector2(120f, -26f), new Vector2(200f, 44f));

            TMP_Text effect = Text("Effect", row, 32f, Ink, FontStyles.Normal);
            Place(effect.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(-20f, 0f), new Vector2(360f, 90f));

            Button buy = Button("Buy", row, Vermilion, out TMP_Text price);
            price.fontSize = 38f;
            Place((RectTransform)buy.transform, new Vector2(1f, 0.5f), new Vector2(-105f, 0f), new Vector2(180f, 90f));

            var view = row.gameObject.AddComponent<UpgradeRowView>();
            SerializedFields.Set(view, "_level", level);
            SerializedFields.Set(view, "_effect", effect);
            SerializedFields.Set(view, "_buy", buy);
            SerializedFields.Set(view, "_price", price);
            SerializedFields.Set(view, "_shake", Shake(buy));
            return view;
        }

        private static ButtonShake Shake(Button button)
        {
            var shake = button.gameObject.AddComponent<ButtonShake>();
            SerializedFields.Set(shake, "_target", button.transform);
            return shake;
        }
    }
}
