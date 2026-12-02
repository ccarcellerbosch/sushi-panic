using SushiPanic.Game.Feedback;
using SushiPanic.Game.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using static SushiPanic.Editor.UiBuilder;

namespace SushiPanic.Editor
{
    /// <summary>
    /// Builds the HUD at the top of the screen (spec §10): the coin counter. Orders live on the customers' bubbles,
    /// not here. Layout in canvas units of the 1080 x 2400 reference resolution.
    /// </summary>
    internal static class HudBuilder
    {
        private const float Margin = 24f;

        public static void BuildCoinCounter(RectTransform parent, FeelConfig feel)
        {
            RectTransform pill = Card("Coins", parent, Paper);
            Place(pill, new Vector2(1f, 1f), new Vector2(-Margin - 160f, -Margin - 55f), new Vector2(320f, 110f));

            RectTransform coin = Rect("Coin", pill);
            Place(coin, new Vector2(0f, 0.5f), new Vector2(62f, 0f), new Vector2(84f, 84f));
            var coinImage = coin.gameObject.AddComponent<Image>();
            coinImage.sprite = IconPainter.PawCoin();
            coinImage.preserveAspect = true;
            coinImage.raycastTarget = false;

            TMP_Text label = Text("Amount", pill, 56f, Ink, FontStyles.Bold);
            label.alignment = TextAlignmentOptions.MidlineRight;
            Place(label.rectTransform, new Vector2(1f, 0.5f), new Vector2(-120f, 0f), new Vector2(200f, 90f));
            label.text = "0";

            var view = pill.gameObject.AddComponent<CoinCounterView>();
            SerializedFields.Set(view, "_label", label);
            SerializedFields.Set(view, "_punchTarget", pill);
            SerializedFields.Set(view, "_feel", feel);
        }
    }
}
