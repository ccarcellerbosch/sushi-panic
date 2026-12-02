using System;
using SushiPanic.Domain.Board;
using SushiPanic.Domain.Orders;
using SushiPanic.Domain.Services;
using SushiPanic.Game.Dishes;
using SushiPanic.Game.UI;
using SushiPanic.Game.Interaction;
using TMPro;
using UnityEngine;

namespace SushiPanic.Game.Dining
{
    /// <summary>
    /// The order of a table, floating above it (spec §7): every dish with its level and a tick once it is on the
    /// board, a ready colour once the whole order is, and for a VIP the time left. Tapping it asks to serve the table;
    /// the owner decides what that means. Sleeps (disables Update) unless a VIP's bar is running.
    /// </summary>
    public sealed class OrderBubble : MonoBehaviour, ITappable
    {
        [SerializeField] private MeshRenderer _background;
        [SerializeField] private Material _waitingMaterial;
        [SerializeField] private Material _readyMaterial;
        [Tooltip("One slot per dish an order can hold: the dish colour, its level and a tick.")]
        [SerializeField] private GameObject[] _slots = Array.Empty<GameObject>();
        [SerializeField] private MeshRenderer[] _icons = Array.Empty<MeshRenderer>();
        [SerializeField] private MeshFilter[] _iconMeshes = Array.Empty<MeshFilter>();
        [SerializeField] private TMP_Text[] _levels = Array.Empty<TMP_Text>();
        [SerializeField] private GameObject[] _ticks = Array.Empty<GameObject>();
        [Tooltip("Distance between the dishes of a two-dish order.")]
        [SerializeField, Min(0f)] private float _slotSpacingMetres = 0.27f;
        [Tooltip("VIP only: a bar that empties as their patience runs out.")]
        [SerializeField] private GameObject _timer;
        [SerializeField] private Transform _timerFill;

        private readonly LazyService<IOrderService> _orders = new LazyService<IOrderService>();

        private int _table;
        private Action<int> _onTapped;
        private BarFill _timerBar;
        private TimeSpan _patience;

        /// <summary>Called once, by whoever owns the table's bubble.</summary>
        public void Setup(int table, Action<int> onTapped, Quaternion facing)
        {
            _table = table;
            _onTapped = onTapped;
            _timerBar = new BarFill(_timerFill);
            transform.rotation = facing;

            // The bubble faces the camera; its dishes keep the world's up, so they look as they do on the board.
            Quaternion upright = Quaternion.Inverse(facing);
            foreach (MeshFilter icon in _iconMeshes)
            {
                icon.transform.localRotation = upright;
            }

            Hide();
        }

        public void Show(Order order, DishCatalogue dishes)
        {
            float firstX = -(order.Count - 1) * _slotSpacingMetres * 0.5f;
            for (int slot = 0; slot < _slots.Length; slot++)
            {
                bool isUsed = slot < order.Count;
                _slots[slot].SetActive(isUsed);
                if (!isUsed)
                {
                    continue;
                }

                Item dish = order[slot];
                _slots[slot].transform.localPosition = new Vector3(firstX + slot * _slotSpacingMetres, 0f, 0f);
                _iconMeshes[slot].sharedMesh = dishes.Model(dish);
                _icons[slot].sharedMaterial = dishes.DishMaterial;
                _levels[slot].gameObject.SetActive(!dishes.HasOwnModel(dish));
                _levels[slot].SetText("{0}", dish.Level);
                _ticks[slot].SetActive(false);
            }

            _patience = order.Patience;
            _timer.SetActive(order.IsVip);
            SetTimeLeft(1f);
            _background.sharedMaterial = _waitingMaterial;
            gameObject.SetActive(true);
            enabled = order.IsVip;
        }

        public void Hide()
        {
            gameObject.SetActive(false);
            enabled = false;
        }

        public void SetDishReady(int dish, bool isReady) => _ticks[dish].SetActive(isReady);

        public void SetOrderReady(bool isReady) => _background.sharedMaterial = isReady ? _readyMaterial : _waitingMaterial;

        public void OnTapped() => _onTapped(_table);

        /// <summary>Shrinks the VIP bar toward its left end: 1 is full patience, 0 is gone.</summary>
        public void SetTimeLeft(float fraction) => _timerBar.Show(fraction);

        private void Update()
        {
            if (_orders.Value.TryGetTimeLeft(_table, out TimeSpan timeLeft))
            {
                SetTimeLeft((float)(timeLeft.TotalSeconds / _patience.TotalSeconds));
            }
        }
    }
}
