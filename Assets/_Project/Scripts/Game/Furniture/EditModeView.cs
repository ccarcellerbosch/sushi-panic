using System;
using SushiPanic.Domain.Floor;
using SushiPanic.Domain.Services;
using SushiPanic.Game.Dining;
using SushiPanic.Game.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SushiPanic.Game.Furniture
{
    /// <summary>
    /// Edit mode (spec §9). The HUD button turns it on and off. While it is on, a tap selects a piece and a drag moves
    /// it: the footprint turns green or red as the floor service checks each cell, and a refused drop goes back with a
    /// toast saying why. The bar at the bottom turns the selected piece or stores it. Customers keep coming meanwhile.
    /// </summary>
    public sealed class EditModeView : MonoBehaviour, IFurnitureEditor
    {

        // The dining area fills the top half of the screen (spec §10): new pieces land in the middle of it.
        private static readonly Vector3 LandingViewportPoint = new Vector3(0.5f, 0.68f, 0f);

        [SerializeField] private FurnitureLayoutView _layout;
        [SerializeField] private DiningFloor _floor;
        [Tooltip("Knows which tables still have cats on them, eating or walking out.")]
        [SerializeField] private DiningView _dining;
        [SerializeField] private FurnitureCatalogue _catalogue;
        [SerializeField] private MessageToastView _toast;
        [Tooltip("A bought piece lands near what it looks at.")]
        [SerializeField] private Camera _camera;

        [Header("HUD")]
        [SerializeField] private Button _toggle;
        [SerializeField] private Image _toggleIcon;
        [Tooltip("Shown while not editing: a chair.")]
        [SerializeField] private Sprite _editIcon;
        [Tooltip("Shown while editing: a check mark that ends it.")]
        [SerializeField] private Sprite _doneIcon;

        [Header("Bar, shown in edit mode")]
        [SerializeField] private GameObject _bar;
        [Tooltip("Shown while nothing is selected.")]
        [SerializeField] private GameObject _hint;
        [SerializeField] private GameObject _selection;
        [SerializeField] private TMP_Text _selectionName;
        [SerializeField] private Button _rotate;
        [SerializeField] private Button _store;

        private readonly LazyService<IFloorService> _floorService = new LazyService<IFloorService>();

        private FurnitureView _selected;
        private FurnitureView _dragged;
        private FurniturePlacement _candidate;

        // The finger's cell minus the piece's corner when the drag began, so the piece doesn't jump under the finger.
        private FloorCell _grab;
        private bool _isEditing;

        public bool IsEditing => _isEditing;

        /// <summary>
        /// Places a piece from the inventory on the free spot nearest the middle of the dining area on screen, and
        /// selects it in edit mode, so the player can move it where they want. False, with a toast, when the floor has
        /// no room for it.
        /// </summary>
        public bool TryPlaceFromInventory(int furniture)
        {
            IFloorService floor = _floorService.Value;
            _floor.TryRaycast(_camera.ViewportPointToRay(LandingViewportPoint), out Vector3 looked);
            if (!floor.TryFindSpot(furniture, _floor.CellAt(looked), out FurniturePlacement spot))
            {
                _toast.Show(PlacementMessages.NoRoom);
                return false;
            }

            if (floor.Place(spot, out PlacedFurniture placed) != PlacementCheck.Allowed)
            {
                throw new InvalidOperationException("The floor offered a spot, then refused it.");
            }

            SetEditing(true);
            if (_layout.TryGetView(placed.Id, out FurnitureView view))
            {
                Select(view);
            }

            return true;
        }

        public void OnFurnitureTapped(FurnitureView piece)
        {
            if (_isEditing)
            {
                Select(piece);
            }
        }

        public void OnFurnitureDragBegin(FurnitureView piece, Ray ray)
        {
            if (!_isEditing || _dragged != null || !_floor.TryRaycast(ray, out Vector3 point))
            {
                return;
            }

            Select(piece);
            if (RefuseIfBusy(piece))
            {
                return;
            }

            FloorCell finger = _floor.CellAt(point);
            FloorCell origin = piece.Placement.Origin;
            _grab = new FloorCell(finger.X - origin.X, finger.Y - origin.Y);
            _candidate = piece.Placement;
            _dragged = piece;
            piece.BeginDrag();
        }

        public void OnFurnitureDrag(FurnitureView piece, Ray ray)
        {
            if (piece != _dragged || !_floor.TryRaycast(ray, out Vector3 point))
            {
                return;
            }

            FloorCell finger = _floor.CellAt(point);
            FurniturePlacement candidate = FitInside(_candidate.MovedTo(new FloorCell(finger.X - _grab.X, finger.Y - _grab.Y)));
            if (candidate.Origin == _candidate.Origin)
            {
                return;
            }

            // Checked once per new cell, not per frame: the check floods the floor.
            _candidate = candidate;
            bool isAllowed = _floorService.Value.CheckMove(piece.Id, candidate) == PlacementCheck.Allowed;
            piece.DragTo(_layout.PositionOf(candidate), FurnitureLayoutView.RotationOf(candidate), isAllowed);
        }

        public void OnFurnitureDragEnd(FurnitureView piece, Ray ray, bool cancelled)
        {
            if (piece != _dragged)
            {
                return;
            }

            _dragged = null;
            if (!cancelled && _candidate.Origin != piece.Placement.Origin)
            {
                PlacementCheck check = _floorService.Value.Move(piece.Id, _candidate);
                if (check == PlacementCheck.Allowed)
                {
                    piece.ShowFootprint(true);
                    return;
                }

                _toast.Show(PlacementMessages.Reason(check));
            }

            _layout.Restore(piece);
            piece.ShowFootprint(true);
        }

        private void Awake()
        {
            _toggle.onClick.AddListener(Toggle);
            _rotate.onClick.AddListener(Rotate);
            _store.onClick.AddListener(Store);
            _floorService.Value.OnFurnitureStored += HandleFurnitureStored;
            SetEditing(false);
        }

        private void OnDestroy()
        {
            _toggle.onClick.RemoveListener(Toggle);
            _rotate.onClick.RemoveListener(Rotate);
            _store.onClick.RemoveListener(Store);
            if (_floorService.IsResolved)
            {
                _floorService.Value.OnFurnitureStored -= HandleFurnitureStored;
            }
        }

        private void Toggle() => SetEditing(!_isEditing);

        private void SetEditing(bool isEditing)
        {
            if (!isEditing)
            {
                // Leaving mid-drag puts the piece back where it stands.
                if (_dragged != null)
                {
                    _layout.Restore(_dragged);
                    _dragged = null;
                }

                Deselect();
            }

            _isEditing = isEditing;
            _layout.SetEditable(isEditing);
            _toggleIcon.sprite = isEditing ? _doneIcon : _editIcon;
            _bar.SetActive(isEditing);
        }

        private void Rotate()
        {
            if (_selected == null || RefuseIfBusy(_selected))
            {
                return;
            }

            PlacementCheck check = _floorService.Value.Move(_selected.Id, FitInside(TurnInPlace(_selected.Placement)));
            if (check != PlacementCheck.Allowed)
            {
                _toast.Show(PlacementMessages.Reason(check));
            }
        }

        private void Store()
        {
            if (_selected == null || RefuseIfBusy(_selected))
            {
                return;
            }

            PlacementCheck check = _floorService.Value.Store(_selected.Id);
            if (check != PlacementCheck.Allowed)
            {
                _toast.Show(PlacementMessages.Reason(check));
            }
        }

        private void HandleFurnitureStored(PlacedFurniture placed)
        {
            if (_selected != null && _selected.Id == placed.Id)
            {
                Deselect();
            }
        }

        // The floor refuses tables with an order; cats still eating or walking out keep theirs busy too.
        private bool RefuseIfBusy(FurnitureView piece)
        {
            if (piece.TableSlot == PlacedFurniture.NoTable || !_dining.HasCustomersAt(piece.TableSlot))
            {
                return false;
            }

            _toast.Show(PlacementMessages.Reason(PlacementCheck.TableInUse));
            return true;
        }

        private void Select(FurnitureView piece)
        {
            if (_selected != null && _selected != piece)
            {
                _selected.HideFootprint();
            }

            _selected = piece;
            piece.ShowFootprint(true);
            ShowSelection();
        }

        private void Deselect()
        {
            if (_selected != null)
            {
                _selected.HideFootprint();
            }

            _selected = null;
            ShowSelection();
        }

        private void ShowSelection()
        {
            bool hasSelection = _selected != null;
            _hint.SetActive(!hasSelection);
            _selection.SetActive(hasSelection);
            if (hasSelection)
            {
                _selectionName.text = _catalogue.DisplayName(_selected.Placement.Furniture);
            }
        }

        // Turns about the footprint's middle. Truncating halves keep a piece in place turn after turn, instead of
        // creeping a cell each time.
        private FurniturePlacement TurnInPlace(FurniturePlacement placement)
        {
            FurnitureDefinition definition = _floorService.Value.Furniture[placement.Furniture];
            FurniturePlacement turned = placement.Rotated();
            FloorRect before = placement.Footprint(definition);
            FloorRect after = turned.Footprint(definition);
            return turned.MovedTo(new FloorCell(before.X + (before.Width - after.Width) / 2, before.Y + (before.Height - after.Height) / 2));
        }

        // A dragged or turned piece stays whole on the floor, so it never vanishes past the edge.
        private FurniturePlacement FitInside(FurniturePlacement placement)
        {
            FloorPlan plan = _floorService.Value.Plan;
            FloorRect footprint = placement.Footprint(_floorService.Value.Furniture[placement.Furniture]);
            int x = Mathf.Clamp(footprint.X, 0, plan.Columns - footprint.Width);
            int y = Mathf.Clamp(footprint.Y, 0, plan.Rows - footprint.Height);
            return placement.MovedTo(new FloorCell(x, y));
        }
    }
}
