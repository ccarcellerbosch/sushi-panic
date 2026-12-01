using System;
using System.Collections.Generic;
using SushiPanic.Domain.Orders;
using SushiPanic.Domain.Services;
using SushiPanic.Game.Dishes;
using SushiPanic.Game.Feedback;
using SushiPanic.Game.Interaction;
using UnityEngine;

namespace SushiPanic.Game.Dining
{
    /// <summary>
    /// One customer cat, pooled by <see cref="DiningView"/>: it walks in, shows its order, eats what it is served and
    /// walks out. A tap skips its order (spec §7). It decides nothing about the order; the motion lives in
    /// <see cref="CatMotion"/>.
    /// </summary>
    public sealed class CustomerView : MonoBehaviour, ITappable
    {
        private const int NoTable = -1;

        [Tooltip("Body, head, ears and tail: every part that takes the fur colour.")]
        [SerializeField] private Renderer[] _fur;
        [SerializeField] private OrderBubble _bubble;
        [SerializeField] private Collider _collider;
        [Tooltip("Height of the mouth above the feet: served dishes fly there.")]
        [SerializeField, Min(0f)] private float _mouthHeightMetres = 0.42f;

        private readonly LazyService<IOrderService> _orders = new LazyService<IOrderService>();

        private CatMotion _motion;
        private Quaternion _bubbleRotation;
        private Action<CustomerView> _onDoneEating;
        private Action<CustomerView> _onGone;
        private Phase _phase;
        private Order _order;
        private DishCatalogue _dishes;
        private float _dishArrivesInSeconds;

        private enum Phase
        {
            Arriving,
            Seated,
            WaitingForDish,
            Eating,
            Leaving,
        }

        /// <summary>The table whose order this cat holds, or -1 once it has been served or skipped.</summary>
        public int Table { get; private set; } = NoTable;

        /// <summary>The table the cat sat at, kept after it leaves so its way out can be found.</summary>
        public int LastTable { get; private set; } = NoTable;

        public Vector3 Mouth => transform.position + Vector3.up * _mouthHeightMetres;

        /// <summary>Called once, when the pool creates the cat.</summary>
        public void Setup(CatFeel feel, int maxWaypoints, Quaternion bubbleRotation, Action<CustomerView> onDoneEating,
            Action<CustomerView> onGone)
        {
            _motion = new CatMotion(feel, maxWaypoints);
            _bubbleRotation = bubbleRotation;
            _onDoneEating = onDoneEating;
            _onGone = onGone;
        }

        // Pool callbacks.
        public void Activate() => gameObject.SetActive(true);

        public void Deactivate() => gameObject.SetActive(false);

        public void Arrive(int table, Material fur, Order order, DishCatalogue dishes, List<Vector3> path, float seatYaw)
        {
            Table = table;
            LastTable = table;
            _order = order;
            _dishes = dishes;
            foreach (Renderer part in _fur)
            {
                part.sharedMaterial = fur;
            }

            _bubble.Hide();
            _collider.enabled = true;
            _motion.Place(path[0], seatYaw);
            _motion.WalkAlong(path, seatYaw);
            _phase = Phase.Arriving;
            Apply();
        }

        /// <summary>The order was served: the dish is on its way, and the cat eats once it lands and the cat is seated.</summary>
        public void ServeDish(float dishArrivesInSeconds)
        {
            Table = NoTable;
            _bubble.Hide();
            _dishArrivesInSeconds = dishArrivesInSeconds;
            _phase = Phase.WaitingForDish;
        }

        public void Leave(List<Vector3> path, float finalYaw)
        {
            Table = NoTable;
            _bubble.Hide();
            _collider.enabled = false;
            _motion.WalkAlong(path, finalYaw);
            _phase = Phase.Leaving;
        }

        public void OnTapped()
        {
            if (Table != NoTable)
            {
                _orders.Value.Skip(Table);
            }
        }

        private void Update()
        {
            float deltaTime = Time.deltaTime;
            _motion.Step(deltaTime);

            switch (_phase)
            {
                case Phase.Arriving when !_motion.IsWalking:
                    _phase = Phase.Seated;
                    _bubble.Show(_order, _dishes);
                    break;

                case Phase.WaitingForDish:
                    _dishArrivesInSeconds -= deltaTime;
                    if (_dishArrivesInSeconds <= 0f && !_motion.IsWalking)
                    {
                        _motion.Eat();
                        _phase = Phase.Eating;
                    }

                    break;

                case Phase.Eating when !_motion.IsActing:
                    _onDoneEating(this);
                    break;

                case Phase.Leaving when !_motion.IsWalking:
                    _onGone(this);
                    return;
            }

            Apply();
        }

        private void Apply()
        {
            transform.SetPositionAndRotation(_motion.Position, _motion.Rotation);
            transform.localScale = _motion.Scale;

            // The bubble faces the camera whichever way the cat turns.
            _bubble.transform.rotation = _bubbleRotation;
        }
    }
}
