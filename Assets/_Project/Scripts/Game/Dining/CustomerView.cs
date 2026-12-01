using System;
using System.Collections.Generic;
using SushiPanic.Domain.Floor;
using SushiPanic.Domain.Orders;
using SushiPanic.Game.Feedback;
using UnityEngine;

namespace SushiPanic.Game.Dining
{
    /// <summary>
    /// One customer cat, pooled by <see cref="DiningView"/>: it walks in, sits down, eats the dish it is served and
    /// walks out. The order belongs to its table and shows on the table's <see cref="OrderBubble"/>. It decides
    /// nothing; the motion lives in <see cref="CatMotion"/>.
    /// </summary>
    public sealed class CustomerView : MonoBehaviour
    {
        private const int NoTable = -1;

        [Tooltip("Body, head, ears and tail: every part that takes the fur colour.")]
        [SerializeField] private Renderer[] _fur;
        [Tooltip("Only VIPs wear them.")]
        [SerializeField] private GameObject _sunglasses;
        [Tooltip("Height of the mouth above the feet: served dishes fly there.")]
        [SerializeField, Min(0f)] private float _mouthHeightMetres = 0.42f;

        private CatMotion _motion;
        private Action<CustomerView> _onSeated;
        private Action<CustomerView> _onDoneEating;
        private Action<CustomerView> _onGone;
        private Phase _phase;
        private float _dishArrivesInSeconds;

        private enum Phase
        {
            Arriving,
            Seated,
            WaitingForDish,
            Eating,
            Leaving,
        }

        /// <summary>The table whose order this cat is part of, or -1 once it has been served or has left.</summary>
        public int Table { get; private set; } = NoTable;

        /// <summary>The table the cat sat at, kept after it leaves so its way out can be found.</summary>
        public int LastTable { get; private set; } = NoTable;

        /// <summary>The floor cell the cat sat on, kept so its way out starts there even if the table moves later.</summary>
        public FloorCell Seat { get; private set; }

        public bool IsSeated => _phase == Phase.Seated;

        public Vector3 Mouth => transform.position + Vector3.up * _mouthHeightMetres;

        /// <summary>Called once, when the pool creates the cat.</summary>
        public void Setup(CatFeel feel, int maxWaypoints, Action<CustomerView> onSeated, Action<CustomerView> onDoneEating,
            Action<CustomerView> onGone)
        {
            _motion = new CatMotion(feel, maxWaypoints);
            _onSeated = onSeated;
            _onDoneEating = onDoneEating;
            _onGone = onGone;
        }

        // Pool callbacks.
        public void Activate() => gameObject.SetActive(true);

        public void Deactivate() => gameObject.SetActive(false);

        public void Arrive(int table, FloorCell seat, bool isVip, Material fur, List<Vector3> path, float seatYaw, float startDelaySeconds)
        {
            Table = table;
            LastTable = table;
            Seat = seat;
            foreach (Renderer part in _fur)
            {
                part.sharedMaterial = fur;
            }

            _sunglasses.SetActive(isVip);
            _motion.Place(path[0], seatYaw);
            _motion.WalkAlong(path, seatYaw, startDelaySeconds);
            _phase = Phase.Arriving;
            Apply();
        }

        /// <summary>The order was served: the dish is on its way, and the cat eats once it lands and the cat is seated.</summary>
        public void ServeDish(float dishArrivesInSeconds)
        {
            Table = NoTable;
            _dishArrivesInSeconds = dishArrivesInSeconds;
            _phase = Phase.WaitingForDish;
        }

        public void Leave(List<Vector3> path, float finalYaw)
        {
            Table = NoTable;
            _motion.WalkAlong(path, finalYaw);
            _phase = Phase.Leaving;
        }

        private void Update()
        {
            float deltaTime = Time.deltaTime;
            _motion.Step(deltaTime);

            switch (_phase)
            {
                case Phase.Arriving when !_motion.IsWalking:
                    _phase = Phase.Seated;
                    _onSeated(this);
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
        }
    }
}
