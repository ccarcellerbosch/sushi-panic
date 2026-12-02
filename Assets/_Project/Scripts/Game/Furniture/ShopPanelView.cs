using System;
using SushiPanic.Domain.Floor;
using SushiPanic.Domain.Services;
using SushiPanic.Game.Feedback;
using UnityEngine;
using UnityEngine.UI;

namespace SushiPanic.Game.Furniture
{
    /// <summary>
    /// The furniture shop (spec §9), opened from the HUD. A bought piece goes straight onto the first free spot and
    /// is selected in edit mode, so the player moves it where they like; when the floor is full it waits in storage,
    /// and its row offers to place it later. Refusals shake the button. Modal: its backdrop takes every touch.
    /// </summary>
    public sealed class ShopPanelView : MonoBehaviour
    {
        [SerializeField] private GameObject _panel;
        [SerializeField] private Button _open;
        [SerializeField] private Button _close;
        [Tooltip("One row per piece, in the rules' order.")]
        [SerializeField] private ShopRowView[] _rows = Array.Empty<ShopRowView>();
        [SerializeField] private FurnitureCatalogue _catalogue;
        [SerializeField] private EditModeView _editMode;
        [SerializeField] private FeelConfig _feel;

        private readonly LazyService<IFloorService> _floor = new LazyService<IFloorService>();

        public bool IsOpen => _panel.activeSelf;

        private void Awake()
        {
            IFloorService floor = _floor.Value;
            if (_rows.Length != floor.Furniture.Count)
            {
                throw new InvalidOperationException(
                    $"The shop has {_rows.Length} rows; the rules have {floor.Furniture.Count} pieces. Rebuild the scene.");
            }

            Action<int> buy = Buy;
            Action<int> place = Place;
            for (int furniture = 0; furniture < _rows.Length; furniture++)
            {
                _rows[furniture].Setup(furniture, _catalogue.DisplayName(furniture), buy, place);
            }

            _open.onClick.AddListener(Open);
            _close.onClick.AddListener(Close);
            floor.OnFurnitureBought += HandleFurnitureBought;
            floor.OnFurniturePlaced += HandleStorageChanged;
            floor.OnFurnitureStored += HandleStorageChanged;
            _panel.SetActive(false);
        }

        private void OnDestroy()
        {
            _open.onClick.RemoveListener(Open);
            _close.onClick.RemoveListener(Close);
            if (_floor.IsResolved)
            {
                IFloorService floor = _floor.Value;
                floor.OnFurnitureBought -= HandleFurnitureBought;
                floor.OnFurniturePlaced -= HandleStorageChanged;
                floor.OnFurnitureStored -= HandleStorageChanged;
            }
        }

        private void Open()
        {
            _panel.SetActive(true);
            Refresh();
        }

        private void Close() => _panel.SetActive(false);

        private void Buy(int furniture)
        {
            switch (_floor.Value.Buy(furniture))
            {
                case ShopOutcome.Bought:
                    Place(furniture);
                    break;
                case ShopOutcome.NotEnoughCoins:
                case ShopOutcome.SoldOut:
                    _rows[furniture].Refuse(_feel.Ui);
                    break;
            }
        }

        private void Place(int furniture)
        {
            if (_editMode.TryPlaceFromInventory(furniture))
            {
                Close();
            }
        }

        private void HandleFurnitureBought(int furniture) => Refresh();

        private void HandleStorageChanged(PlacedFurniture placed) => Refresh();

        private void Refresh()
        {
            if (!_panel.activeSelf)
            {
                return;
            }

            IFloorService floor = _floor.Value;
            for (int furniture = 0; furniture < _rows.Length; furniture++)
            {
                FurnitureDefinition definition = floor.Furniture[furniture];
                int left = definition.MaxBought > 0 ? definition.MaxBought - floor.Bought(furniture) : -1;
                _rows[furniture].Show(definition.Price, left, floor.Owned(furniture));
            }
        }
    }
}
