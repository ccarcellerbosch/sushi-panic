using System;
using SushiPanic.Game.Feedback;
using SushiPanic.Game.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SushiPanic.Game.Furniture
{
    /// <summary>One piece in the shop (spec §9): its name, what it costs or that it sold out, how many wait in storage.</summary>
    public sealed class ShopRowView : MonoBehaviour
    {
        private const string SoldOutText = "Sold out";

        [SerializeField] private TMP_Text _name;
        [SerializeField] private TMP_Text _stock;
        [SerializeField] private Button _buy;
        [SerializeField] private TMP_Text _price;
        [SerializeField] private ButtonShake _buyShake;
        [Tooltip("Shown while pieces wait in storage: puts one on the floor.")]
        [SerializeField] private Button _place;
        [SerializeField] private TMP_Text _placeLabel;

        private int _furniture;
        private Action<int> _onBuy;
        private Action<int> _onPlace;

        public void Setup(int furniture, string displayName, Action<int> onBuy, Action<int> onPlace)
        {
            _furniture = furniture;
            _onBuy = onBuy;
            _onPlace = onPlace;
            _name.text = displayName;
            _buy.onClick.AddListener(Buy);
            _place.onClick.AddListener(Place);
        }

        /// <param name="left">How many the shop still sells, or -1 for no limit.</param>
        public void Show(int price, int left, int stored)
        {
            bool isSoldOut = left == 0;
            _buy.interactable = !isSoldOut;
            if (isSoldOut)
            {
                _price.SetText(SoldOutText);
            }
            else
            {
                _price.SetText("{0}", price);
            }

            if (left > 0)
            {
                _stock.SetText("{0} left", left);
            }
            else
            {
                _stock.SetText(string.Empty);
            }

            _place.gameObject.SetActive(stored > 0);
            _placeLabel.SetText("Place ({0})", stored);
        }

        public void Refuse(UiFeel feel) => _buyShake.Play(feel.ButtonNo);

        private void OnDestroy()
        {
            _buy.onClick.RemoveListener(Buy);
            _place.onClick.RemoveListener(Place);
        }

        private void Buy() => _onBuy(_furniture);

        private void Place() => _onPlace(_furniture);
    }
}
