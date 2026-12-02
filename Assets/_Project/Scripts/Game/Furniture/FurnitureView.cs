using SushiPanic.Domain.Floor;
using SushiPanic.Feel;
using SushiPanic.Game.Feedback;
using SushiPanic.Game.Interaction;
using UnityEngine;

namespace SushiPanic.Game.Furniture
{
    /// <summary>
    /// One piece of furniture on the floor (spec §9), pooled by <see cref="FurnitureLayoutView"/>. It stands where the
    /// floor service says; in edit mode it reports taps and drags to the <see cref="IFurnitureEditor"/>. The root
    /// snaps from cell to cell, so the footprint plate shows exactly where the piece would go, while the model glides
    /// after it, lifted while dragged and dropping in with a squash once placed. Sleeps (disables Update) at rest.
    /// </summary>
    public sealed class FurnitureView : MonoBehaviour, ITappable, IDraggable
    {
        private const float SettledOffsetMetres = 0.001f;

        [Tooltip("Everything that moves and squashes; its pivot sits on the floor under the footprint's middle.")]
        [SerializeField] private Transform _model;
        [Tooltip("Picks the piece in edit mode only, so it never gets in the way of play.")]
        [SerializeField] private Collider _collider;
        [Tooltip("A flat plate under the piece, shown while it is selected: green where it may stand, red where not.")]
        [SerializeField] private Renderer _footprint;
        [SerializeField] private Material _allowedFootprint;
        [SerializeField] private Material _refusedFootprint;

        private FurnitureFeel _feel;
        private IFurnitureEditor _editor;
        private VfxPlayer _vfx;
        private bool _isDragged;
        private Tween _drop;
        private float _dropFromMetres;
        private Spring _squash;

        public int Id { get; private set; }

        public FurniturePlacement Placement { get; private set; }

        /// <summary>For a table, its order slot; <see cref="PlacedFurniture.NoTable"/> otherwise.</summary>
        public int TableSlot { get; private set; } = PlacedFurniture.NoTable;

        /// <summary>Called once, when the pool creates the piece.</summary>
        public void Setup(FurnitureFeel feel, IFurnitureEditor editor, VfxPlayer vfx)
        {
            _feel = feel;
            _editor = editor;
            _vfx = vfx;
            _footprint.enabled = false;
            _collider.enabled = false;
            enabled = false;
        }

        /// <summary>
        /// Stands the piece where it is placed. With <paramref name="drop"/>, the model falls in from where it is, or
        /// from above for a piece that just appeared, and lands with a squash.
        /// </summary>
        public void Show(PlacedFurniture placed, Vector3 position, Quaternion rotation, bool drop, bool isNew)
        {
            Id = placed.Id;
            Placement = placed.Placement;
            TableSlot = placed.TableSlot;
            MoveRoot(position, rotation);
            _isDragged = false;

            if (isNew)
            {
                _model.localPosition = new Vector3(0f, drop ? _feel.DropMetres : 0f, 0f);
            }

            if (drop)
            {
                _dropFromMetres = _model.localPosition.y;
                _drop = Tween.Start(_feel.DropSeconds);
                enabled = true;
            }
            else
            {
                Rest();
            }
        }

        public void SetEditable(bool isEditable) => _collider.enabled = isEditable;

        public void ShowFootprint(bool isAllowed)
        {
            _footprint.sharedMaterial = isAllowed ? _allowedFootprint : _refusedFootprint;
            _footprint.enabled = true;
        }

        public void HideFootprint() => _footprint.enabled = false;

        /// <summary>Lifts the model off the floor until <see cref="Show"/> puts it down.</summary>
        public void BeginDrag()
        {
            _isDragged = true;
            _drop = default;
            enabled = true;
        }

        /// <summary>While dragged: the root jumps to the candidate cells and the model glides after it.</summary>
        public void DragTo(Vector3 position, Quaternion rotation, bool isAllowed)
        {
            MoveRoot(position, rotation);
            ShowFootprint(isAllowed);
        }

        void ITappable.OnTapped() => _editor.OnFurnitureTapped(this);

        void IDraggable.OnPressed()
        {
            // Nothing happens until it is either a tap or a drag.
        }

        void IDraggable.OnReleased()
        {
            // A tap: OnTapped follows.
        }

        void IDraggable.OnDragBegin(Ray ray) => _editor.OnFurnitureDragBegin(this, ray);

        void IDraggable.OnDrag(Ray ray) => _editor.OnFurnitureDrag(this, ray);

        void IDraggable.OnDragEnd(Ray ray, bool cancelled) => _editor.OnFurnitureDragEnd(this, ray, cancelled);

        // The model keeps its place in the world, so the jump of the root never shows.
        private void MoveRoot(Vector3 position, Quaternion rotation)
        {
            Vector3 modelPosition = _model.position;
            transform.SetPositionAndRotation(position, rotation);
            _model.position = modelPosition;
            enabled = true;
        }

        private void Update()
        {
            float deltaTime = Time.deltaTime;
            Vector3 local = _model.localPosition;
            Vector3 glide = Damp.Toward(new Vector3(local.x, 0f, local.z), Vector3.zero, _feel.FollowSharpness, deltaTime);

            float height = 0f;
            if (_isDragged)
            {
                height = Damp.Toward(local.y, _feel.LiftMetres, _feel.FollowSharpness, deltaTime);
            }
            else if (_drop.IsRunning)
            {
                _drop.Step(deltaTime);
                height = Mathf.LerpUnclamped(_dropFromMetres, 0f, _drop.Eased(EaseKind.InCubic));
                if (!_drop.IsRunning)
                {
                    _squash.Impulse(_feel.LandingSquashImpulse);
                    _vfx.Play(VfxCue.Dust, transform.position);
                }
            }

            _model.localPosition = new Vector3(glide.x, height, glide.z);
            _squash.Step(0f, _feel.Squash, deltaTime);
            _model.localScale = SquashStretch.Scale(1f, _squash.Value, _feel.SquashBulge);

            if (!_isDragged && !_drop.IsRunning && _squash.IsSettled(0f) && glide.sqrMagnitude < SettledOffsetMetres * SettledOffsetMetres)
            {
                Rest();
            }
        }

        private void Rest()
        {
            _squash = default;
            _drop = default;
            _model.localPosition = Vector3.zero;
            _model.localScale = Vector3.one;
            enabled = false;
        }
    }
}
