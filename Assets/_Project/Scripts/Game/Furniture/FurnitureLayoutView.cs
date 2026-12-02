using System;
using System.Collections.Generic;
using SushiPanic.Domain.Floor;
using SushiPanic.Domain.Services;
using SushiPanic.Feel;
using SushiPanic.Game.Dining;
using SushiPanic.Game.Feedback;
using UnityEngine;

namespace SushiPanic.Game.Furniture
{
    /// <summary>
    /// Mirrors the furniture of <see cref="IFloorService"/> (spec §9): one pooled <see cref="FurnitureView"/> per
    /// placed piece, posed on the <see cref="DiningFloor"/>. Placing and moving a piece drop it in; storing it puts
    /// its view back in the pool.
    /// </summary>
    public sealed class FurnitureLayoutView : MonoBehaviour
    {
        private const float DegreesPerQuarterTurn = 90f;

        // Pieces of one kind on the floor at once, before the pool grows: the shop's limits keep it small.
        private const int ExpectedPerKind = 2;

        [SerializeField] private DiningFloor _floor;
        [SerializeField] private FurnitureCatalogue _catalogue;
        [SerializeField] private FeelConfig _feel;
        [Tooltip("Gets the taps and drags of every piece.")]
        [SerializeField] private EditModeView _editor;
        [SerializeField] private VfxPlayer _vfx;

        private readonly LazyService<IFloorService> _floorService = new LazyService<IFloorService>();
        private readonly List<FurnitureView> _shown = new List<FurnitureView>();

        private Pool<FurnitureView>[] _pools;
        private bool _isEditable;

        public IReadOnlyList<FurnitureView> Shown => _shown;

        /// <summary>Where a placement puts a piece: the middle of its footprint, on the floor.</summary>
        public Vector3 PositionOf(FurniturePlacement placement) =>
            _floor.AreaCenter(placement.Footprint(_floorService.Value.Furniture[placement.Furniture]));

        public static Quaternion RotationOf(FurniturePlacement placement) =>
            Quaternion.Euler(0f, placement.QuarterTurns * DegreesPerQuarterTurn, 0f);

        public bool TryGetView(int id, out FurnitureView view)
        {
            foreach (FurnitureView shown in _shown)
            {
                if (shown.Id == id)
                {
                    view = shown;
                    return true;
                }
            }

            view = null;
            return false;
        }

        /// <summary>Furniture takes touches only in edit mode.</summary>
        public void SetEditable(bool isEditable)
        {
            _isEditable = isEditable;
            foreach (FurnitureView view in _shown)
            {
                view.SetEditable(isEditable);
            }
        }

        /// <summary>Puts a piece back where the floor says it stands, such as after a refused move.</summary>
        public void Restore(FurnitureView view)
        {
            if (!_floorService.Value.TryFindPlaced(view.Id, out PlacedFurniture placed))
            {
                throw new InvalidOperationException($"Piece {view.Id} isn't on the floor; the furniture view is out of sync.");
            }

            Show(view, placed, drop: true, isNew: false);
        }

        private void Awake()
        {
            IFloorService floor = _floorService.Value;
            if (_catalogue.Count != floor.Furniture.Count)
            {
                throw new InvalidOperationException(
                    $"The furniture catalogue has {_catalogue.Count} pieces; the rules have {floor.Furniture.Count}.");
            }

            _pools = new Pool<FurnitureView>[_catalogue.Count];
            for (int furniture = 0; furniture < _pools.Length; furniture++)
            {
                int kind = furniture;
                _pools[furniture] = new Pool<FurnitureView>(() => Create(kind), Activate, Deactivate, ExpectedPerKind);
            }

            floor.OnFurniturePlaced += HandleFurniturePlaced;
            floor.OnFurnitureMoved += HandleFurnitureMoved;
            floor.OnFurnitureStored += HandleFurnitureStored;

            // What a save put on the floor stands there at once.
            foreach (PlacedFurniture placed in floor.Placed)
            {
                Spawn(placed, drop: false);
            }
        }

        private void OnDestroy()
        {
            if (_floorService.IsResolved)
            {
                IFloorService floor = _floorService.Value;
                floor.OnFurniturePlaced -= HandleFurniturePlaced;
                floor.OnFurnitureMoved -= HandleFurnitureMoved;
                floor.OnFurnitureStored -= HandleFurnitureStored;
            }
        }

        private void HandleFurniturePlaced(PlacedFurniture placed) => Spawn(placed, drop: true);

        private void HandleFurnitureMoved(PlacedFurniture placed)
        {
            if (!TryGetView(placed.Id, out FurnitureView view))
            {
                throw new InvalidOperationException($"No view shows piece {placed.Id}; the furniture view is out of sync.");
            }

            Show(view, placed, drop: true, isNew: false);
        }

        private void HandleFurnitureStored(PlacedFurniture placed)
        {
            if (TryGetView(placed.Id, out FurnitureView view))
            {
                _shown.Remove(view);
                _pools[view.Placement.Furniture].Release(view);
            }
        }

        private void Spawn(PlacedFurniture placed, bool drop)
        {
            FurnitureView view = _pools[placed.Placement.Furniture].Get();
            view.SetEditable(_isEditable);
            _shown.Add(view);
            Show(view, placed, drop, isNew: true);
        }

        private void Show(FurnitureView view, PlacedFurniture placed, bool drop, bool isNew) =>
            view.Show(placed, PositionOf(placed.Placement), RotationOf(placed.Placement), drop, isNew);

        private FurnitureView Create(int furniture)
        {
            FurnitureView view = Instantiate(_catalogue.Prefab(furniture), transform);
            view.Setup(_feel.Furniture, _editor, _vfx);
            return view;
        }

        private static void Activate(FurnitureView view) => view.gameObject.SetActive(true);

        private static void Deactivate(FurnitureView view)
        {
            view.HideFootprint();
            view.gameObject.SetActive(false);
        }
    }
}
