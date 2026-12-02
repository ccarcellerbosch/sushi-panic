using SushiPanic.Game.Dining;
using SushiPanic.Game.Feedback;
using SushiPanic.Game.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using static SushiPanic.Editor.UiBuilder;

namespace SushiPanic.Editor
{
    /// <summary>
    /// Builds the HUD at the top of the screen (spec §10): the coin counter and the coins that fly to it. Orders live
    /// on the customers' bubbles, not here. Layout in canvas units of the 1080 x 2400 reference resolution.
    /// </summary>
    internal static class HudBuilder
    {
        private const float Margin = 24f;

        // Enough for a big order, a sale and a new-dish bonus in the air at once.
        private const int FlyingCoins = 24;
        private const float FlyingCoinSize = 80f;

        public static CoinCounterView BuildCoinCounter(RectTransform parent, FeelConfig feel)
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
            SerializedFields.Set(view, "_coinIcon", coin);
            SerializedFields.Set(view, "_feel", feel);
            return view;
        }

        /// <summary>A layer of pooled coin icons; <see cref="WireCoinFlight"/> connects it once the world exists.</summary>
        public static CoinFlightView BuildCoinFlight(RectTransform parent, CoinCounterView counter, NewDishBannerView banner, FeelConfig feel)
        {
            RectTransform layer = Rect("Flying Coins", parent);
            Stretch(layer);

            Sprite sprite = IconPainter.PawCoin();
            var icons = new Object[FlyingCoins];
            for (int i = 0; i < FlyingCoins; i++)
            {
                RectTransform icon = Rect($"Coin {i}", layer);
                Place(icon, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.one * FlyingCoinSize);
                var image = icon.gameObject.AddComponent<Image>();
                image.sprite = sprite;
                image.preserveAspect = true;
                image.raycastTarget = false;
                icon.gameObject.SetActive(false);
                icons[i] = icon;
            }

            var view = layer.gameObject.AddComponent<CoinFlightView>();
            SerializedFields.Set(view, "_icons", icons);
            SerializedFields.Set(view, "_counter", counter);
            SerializedFields.Set(view, "_bannerBonus", banner.transform.Find("Panel/Bonus"));
            SerializedFields.Set(view, "_feel", feel);
            return view;
        }

        public static void WireCoinFlight(CoinFlightView view, Camera camera, DiningView dining, Transform sellBin, FeedbackDirector feedback)
        {
            SerializedFields.Set(view, "_camera", camera);
            SerializedFields.Set(view, "_dining", dining);
            SerializedFields.Set(view, "_sellBin", sellBin);
            SerializedFields.Set(view, "_feedback", feedback);
        }
    }
}
