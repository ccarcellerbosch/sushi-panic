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
    /// Builds the HUD at the top of the screen (spec §10): the coin counter and one order card per table (spec §7).
    /// Layout in canvas units of the 1080 x 2400 reference resolution.
    /// </summary>
    internal static class HudBuilder
    {
        private const float Margin = 24f;
        private const float CardGap = 16f;
        private const float CardHeight = 200f;
        private const float CardsTop = 160f;
        private const float ReferenceWidth = 1080f;
        private const int IconsPerCard = 2;

        public static void BuildCoinCounter(RectTransform parent, FeelConfig feel)
        {
            RectTransform pill = Card("Coins", parent, Paper);
            Place(pill, new Vector2(1f, 1f), new Vector2(-Margin - 160f, -Margin - 55f), new Vector2(320f, 110f));

            RectTransform coin = Card("Coin", pill, Mustard);
            Place(coin, new Vector2(0f, 0.5f), new Vector2(60f, 0f), new Vector2(70f, 70f));

            TMP_Text label = Text("Amount", pill, 56f, Ink, FontStyles.Bold);
            label.alignment = TextAlignmentOptions.MidlineRight;
            Place(label.rectTransform, new Vector2(1f, 0.5f), new Vector2(-120f, 0f), new Vector2(200f, 90f));
            label.text = "0";

            var view = pill.gameObject.AddComponent<CoinCounterView>();
            SerializedFields.Set(view, "_label", label);
            SerializedFields.Set(view, "_punchTarget", pill);
            SerializedFields.Set(view, "_feel", feel);
        }

        public static void BuildOrderCards(RectTransform parent, int tables, DishCatalogue dishes)
        {
            RectTransform root = Rect("Order Cards", parent);
            Stretch(root);

            float width = (ReferenceWidth - 2f * Margin - (tables - 1) * CardGap) / tables;
            var cards = new Object[tables];
            for (int table = 0; table < tables; table++)
            {
                float centerX = Margin + width * 0.5f + table * (width + CardGap);
                cards[table] = BuildCard(root, table, new Vector2(centerX, -CardsTop - CardHeight * 0.5f), width);
            }

            var view = root.gameObject.AddComponent<OrderCardsView>();
            SerializedFields.Set(view, "_cards", cards);
            SerializedFields.Set(view, "_dishes", dishes);
        }

        private static OrderCardView BuildCard(RectTransform parent, int table, Vector2 center, float width)
        {
            RectTransform root = Rect($"Card {table}", parent);
            Place(root, new Vector2(0f, 1f), center, new Vector2(width, CardHeight));

            // The panel is what shows and hides with the customer.
            RectTransform panel = Card("Panel", root, Paper);
            Stretch(panel);

            var icons = new Object[IconsPerCard];
            var levels = new Object[IconsPerCard];
            for (int index = 0; index < IconsPerCard; index++)
            {
                RectTransform icon = Card($"Icon {index}", panel, Mustard);
                Place(icon, new Vector2(0f, 1f), new Vector2(60f + index * 84f, -60f), new Vector2(72f, 72f));
                TMP_Text level = Text("Level", icon, 38f, Ink, FontStyles.Bold);
                Stretch(level.rectTransform);
                icons[index] = icon.GetComponent<Image>();
                levels[index] = level;
            }

            TMP_Text dishName = Text("Dish", panel, 30f, Ink, FontStyles.Bold);
            dishName.alignment = TextAlignmentOptions.MidlineLeft;
            dishName.textWrappingMode = TextWrappingModes.Normal;
            Place(dishName.rectTransform, new Vector2(0f, 0f), new Vector2(width * 0.5f - 70f, 55f), new Vector2(width - 180f, 80f));

            TMP_Text reward = Text("Reward", panel, 34f, Wood, FontStyles.Bold);
            reward.alignment = TextAlignmentOptions.MidlineRight;
            Place(reward.rectTransform, new Vector2(1f, 1f), new Vector2(-80f, -50f), new Vector2(130f, 60f));

            Button serve = Button("Serve", panel, Vermilion, out TMP_Text serveLabel);
            serveLabel.text = "Serve";
            serveLabel.fontSize = 34f;
            Place((RectTransform)serve.transform, new Vector2(1f, 0f), new Vector2(-85f, 55f), new Vector2(140f, 80f));

            var view = root.gameObject.AddComponent<OrderCardView>();
            SerializedFields.Set(view, "_panel", panel.gameObject);
            SerializedFields.Set(view, "_icons", icons);
            SerializedFields.Set(view, "_iconLevels", levels);
            SerializedFields.Set(view, "_dishName", dishName);
            SerializedFields.Set(view, "_reward", reward);
            SerializedFields.Set(view, "_serve", serve);
            panel.gameObject.SetActive(false);
            return view;
        }
    }
}
