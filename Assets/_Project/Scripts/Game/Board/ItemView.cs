using System;
using SushiPanic.Domain.Board;
using SushiPanic.Feel;
using SushiPanic.Game.Feedback;
using SushiPanic.Game.Interaction;
using TMPro;
using UnityEngine;

namespace SushiPanic.Game.Board
{
    /// <summary>
    /// One dish on the board, pooled by <see cref="BoardView"/>. It shows an item and moves it; it never decides
    /// anything. Gestures go to the <see cref="IItemDragHandler"/>. Sleeps (disables Update) whenever it is at rest.
    /// </summary>
    public sealed class ItemView : MonoBehaviour, IDraggable
    {
        [SerializeField] private MeshFilter _meshFilter;
        [SerializeField] private MeshRenderer _renderer;
        [SerializeField] private Collider _collider;
        [Tooltip("Greybox level number; the dish models of the art pass replace it.")]
        [SerializeField] private TMP_Text _label;
        [Tooltip("Shown while a customer is waiting for this dish (spec §7).")]
        [SerializeField] private GameObject _wantedBadge;

        private ItemFeel _feel;
        private ItemMotion _motion;
        private IItemDragHandler _dragHandler;
        private Action<ItemView> _onRetired;
        private bool _isRetiring;

        /// <summary>The cell this view mirrors. Only <see cref="BoardView"/> changes it.</summary>
        public int Cell { get; private set; }

        /// <summary>Where the item rests: the centre of its cell, on the board surface.</summary>
        public Vector3 Home { get; private set; }

        public Item Item { get; private set; }

        /// <summary>Called once, when the pool creates the view.</summary>
        public void Setup(ItemFeel feel, Vector3 shakeAxis, Quaternion labelRotation, IItemDragHandler dragHandler,
            Action<ItemView> onRetired)
        {
            _feel = feel;
            _motion = new ItemMotion(feel, shakeAxis);
            _dragHandler = dragHandler;
            _onRetired = onRetired;
            _label.transform.rotation = labelRotation;
        }

        /// <param name="showLevel">For a dish without a model of its own, which needs its number to be told apart.</param>
        public void Show(Item item, Mesh mesh, Material material, bool showLevel)
        {
            Item = item;
            _meshFilter.sharedMesh = mesh;
            _renderer.sharedMaterial = material;
            _label.gameObject.SetActive(showLevel);
            _label.SetText("{0}", item.Level);
        }

        public void SetWanted(bool isWanted) => _wantedBadge.SetActive(isWanted);

        public void AssignCell(int cell, Vector3 home)
        {
            Cell = cell;
            Home = home;
        }

        // Pool callbacks.
        public void Activate()
        {
            _isRetiring = false;
            _collider.enabled = true;
            gameObject.SetActive(true);
        }

        public void Deactivate()
        {
            enabled = false;
            gameObject.SetActive(false);
        }

        public void PlaceAtHome()
        {
            _motion.Snap(Home);
            Apply();
            enabled = false;
        }

        public void ArcHome(Vector3 from, ArcTuning arc)
        {
            _motion.Snap(from);
            _motion.ArcTo(Home, arc, ArcEnding.Land);
            Wake();
        }

        public void SettleHome()
        {
            _motion.ScaleTo(1f);
            _motion.SettleAt(Home);
            Wake();
        }

        /// <summary>Flies to a point and vanishes, then goes back to the pool. It can no longer be picked.</summary>
        public void Retire(Vector3 to, ArcTuning arc)
        {
            _isRetiring = true;
            _collider.enabled = false;
            _wantedBadge.SetActive(false);
            _motion.ArcTo(to, arc, ArcEnding.Shrink);
            Wake();
        }

        public void Lift()
        {
            _motion.ScaleTo(_feel.PickedScale);
            Wake();
        }

        public void Follow(Vector3 target)
        {
            _motion.Follow(target);
            Wake();
        }

        public void Pop()
        {
            _motion.PopFrom(_feel.MergePopStartScale);
            Wake();
        }

        public void Pulse(float impulse)
        {
            _motion.Punch(impulse);
            Wake();
        }

        public void ShakeNo()
        {
            _motion.ShakeNo();
            Wake();
        }

        void IDraggable.OnPressed() => _dragHandler.OnItemPressed(this);

        void IDraggable.OnReleased() => _dragHandler.OnItemReleased(this);

        void IDraggable.OnDragBegin(Ray ray) => _dragHandler.OnItemDragBegin(this, ray);

        void IDraggable.OnDrag(Ray ray) => _dragHandler.OnItemDrag(this, ray);

        void IDraggable.OnDragEnd(Ray ray, bool cancelled) => _dragHandler.OnItemDragEnd(this, ray, cancelled);

        private void Update()
        {
            _motion.Step(Time.deltaTime);

            if (_isRetiring && !_motion.IsArcing)
            {
                _isRetiring = false;
                _onRetired(this);
                return;
            }

            Apply();
            if (!_isRetiring && _motion.IsSettled)
            {
                enabled = false;
            }
        }

        // Apply at once: a view fresh from the pool must not show its old pose for a frame before its first Update.
        private void Wake()
        {
            Apply();
            enabled = true;
        }

        private void Apply()
        {
            transform.SetPositionAndRotation(_motion.Position, _motion.Rotation);
            transform.localScale = _motion.Scale;
        }
    }
}
