using System;
using SushiPanic.Domain.Board;
using SushiPanic.Domain.Orders;
using SushiPanic.Game.Dishes;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SushiPanic.Game.UI
{
    /// <summary>
    /// One order card at the top of the screen (spec §7): what a table wants, what it pays, and a Serve button that
    /// appears when the board holds the dishes. It only shows; <see cref="OrderCardsView"/> decides.
    /// </summary>
    public sealed class OrderCardView : MonoBehaviour
    {
        [SerializeField] private GameObject _panel;
        [Tooltip("One icon per item an order can hold.")]
        [SerializeField] private Image[] _icons;
        [SerializeField] private TMP_Text[] _iconLevels;
        [SerializeField] private TMP_Text _dishName;
        [SerializeField] private TMP_Text _reward;
        [SerializeField] private Button _serve;

        private Action<OrderCardView> _onServe;

        public int Table { get; private set; }

        public void Setup(int table, Action<OrderCardView> onServe)
        {
            Table = table;
            _onServe = onServe;
            _serve.onClick.AddListener(Serve);
            Hide();
        }

        public void Show(Order order, DishCatalogue dishes)
        {
            for (int slot = 0; slot < _icons.Length; slot++)
            {
                bool isUsed = slot < order.Count;
                _icons[slot].gameObject.SetActive(isUsed);
                if (isUsed)
                {
                    Item item = order[slot];
                    _icons[slot].color = dishes.Material(item).color;
                    _iconLevels[slot].SetText("{0}", item.Level);
                }
            }

            // Built once per order, not per frame.
            _dishName.text = order.Count == 1
                ? dishes.DishName(order[0])
                : order[0] == order[1] ? "2 x " + dishes.DishName(order[0]) : dishes.DishName(order[0]) + " + " + dishes.DishName(order[1]);
            _reward.SetText("+{0}", order.Reward);
            _panel.SetActive(true);
        }

        public void SetServable(bool isServable) => _serve.gameObject.SetActive(isServable);

        public void Hide() => _panel.SetActive(false);

        private void OnDestroy() => _serve.onClick.RemoveListener(Serve);

        private void Serve() => _onServe(this);
    }
}
