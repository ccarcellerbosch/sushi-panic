using System;
using System.Collections.Generic;
using SushiPanic.Domain.Floor;
using SushiPanic.Domain.Orders;
using SushiPanic.Domain.Services;
using SushiPanic.Feel;
using SushiPanic.Game.Dishes;
using SushiPanic.Game.Feedback;
using UnityEngine;

namespace SushiPanic.Game.Dining
{
    /// <summary>
    /// Mirrors the customers of <see cref="IOrderService"/> (spec §7): a pooled <see cref="CustomerView"/> walks from
    /// the door to its table along a domain path, eats what it is served and walks back out.
    /// </summary>
    public sealed class DiningView : MonoBehaviour
    {
        // A customer who is leaving still walks while the next one comes in, so the pool holds two per table.
        private const int CustomersPerTable = 2;

        // A path is at most every cell once, plus the points outside the door at each end.
        private const int PointsOutsideTheFloor = 2;

        [SerializeField] private DiningFloor _floor;
        [SerializeField] private CustomerView _customerPrefab;
        [SerializeField] private DishCatalogue _dishes;
        [SerializeField] private FeelConfig _feel;
        [Tooltip("Order bubbles face it.")]
        [SerializeField] private Camera _camera;
        [Tooltip("Fur colours, given to customers in turn (spec §11).")]
        [SerializeField] private Material[] _furs = Array.Empty<Material>();
        [Tooltip("Height of the stool top, where a seated customer sits.")]
        [SerializeField, Min(0f)] private float _seatHeightMetres = 0.32f;
        [Tooltip("Where customers appear and vanish, from the entrance cell: outside the door.")]
        [SerializeField] private Vector3 _outsideOffset = new Vector3(1.2f, 0f, 0f);

        private readonly LazyService<IOrderService> _orders = new LazyService<IOrderService>();
        private readonly LazyService<IFloorService> _floorService = new LazyService<IFloorService>();

        private CustomerView[] _seated;
        private Pool<CustomerView> _pool;
        private List<FloorCell> _cells;
        private List<Vector3> _points;
        private Action<CustomerView> _leaveAfterEating;
        private Action<CustomerView> _releaseCustomer;
        private int _arrivals;

        private FloorPlan Plan => _floorService.Value.Plan;

        /// <summary>Where a dish served to this table flies: the customer's mouth, wherever the cat is.</summary>
        public Vector3 ServeTarget(int table)
        {
            CustomerView customer = _seated[table];
            return customer != null ? customer.Mouth : SeatPosition(table);
        }

        private void Awake()
        {
            if (_floor.Columns != Plan.Columns || _floor.Rows != Plan.Rows)
            {
                throw new InvalidOperationException(
                    $"The scene's floor is {_floor.Columns}x{_floor.Rows}, the rules want {Plan.Columns}x{Plan.Rows}. " +
                    "Rebuild the scene: Sushi Panic/Scene/Rebuild Main Scene.");
            }

            IOrderService orders = _orders.Value;
            int cells = Plan.Columns * Plan.Rows;
            _seated = new CustomerView[orders.TableCount];
            _cells = new List<FloorCell>(cells);
            _points = new List<Vector3>(cells + PointsOutsideTheFloor);
            _leaveAfterEating = LeaveAfterEating;
            _releaseCustomer = ReleaseCustomer;

            int capacity = orders.TableCount * CustomersPerTable;
            _pool = new Pool<CustomerView>(CreateCustomer, customer => customer.Activate(), customer => customer.Deactivate(), capacity);
            _pool.Prewarm(capacity);

            orders.OnCustomerArrived += HandleCustomerArrived;
            orders.OnOrderServed += HandleOrderServed;
            orders.OnOrderSkipped += HandleOrderSkipped;

            // Customers already seated, such as after loading a save, sit down at once.
            for (int table = 0; table < orders.TableCount; table++)
            {
                if (orders.TryGetOrder(table, out Order order))
                {
                    _points.Clear();
                    _points.Add(SeatPosition(table));
                    Seat(table, order, _points);
                }
            }
        }

        private void OnDestroy()
        {
            if (!_orders.IsResolved)
            {
                return;
            }

            IOrderService orders = _orders.Value;
            orders.OnCustomerArrived -= HandleCustomerArrived;
            orders.OnOrderServed -= HandleOrderServed;
            orders.OnOrderSkipped -= HandleOrderSkipped;
        }

        private void HandleCustomerArrived(int table, Order order)
        {
            FindPath(Plan.Entrance, SeatOf(table), fromOutside: true);
            Seat(table, order, _points);
        }

        private void HandleOrderServed(int table, Order order, int coins)
        {
            CustomerView customer = TakeSeated(table);
            customer.ServeDish(_feel.Item.ServeArc.DurationSeconds);
        }

        private void HandleOrderSkipped(int table) => Leave(TakeSeated(table));

        private void LeaveAfterEating(CustomerView customer) => Leave(customer);

        private void Seat(int table, Order order, List<Vector3> path)
        {
            CustomerView customer = _pool.Get();
            Material fur = _furs[_arrivals++ % _furs.Length];
            customer.Arrive(table, fur, order, _dishes, path, SeatYaw(table));
            _seated[table] = customer;
        }

        private void Leave(CustomerView customer)
        {
            FindPath(SeatOf(customer.LastTable), Plan.Entrance, fromOutside: false);
            Vector3 last = _points[_points.Count - 1];
            Vector3 beforeLast = _points[_points.Count - 2];
            customer.Leave(_points, YawAlong(last - beforeLast));
        }

        private CustomerView TakeSeated(int table)
        {
            CustomerView customer = _seated[table];
            if (customer == null)
            {
                throw new InvalidOperationException($"No customer view sits at table {table}; the dining view is out of sync.");
            }

            _seated[table] = null;
            return customer;
        }

        /// <summary>
        /// Writes the walk between the door and a seat into <see cref="_points"/>: the domain path through the cells,
        /// the stool top at the seat end, and a point outside the door at the entrance end.
        /// </summary>
        private void FindPath(FloorCell from, FloorCell to, bool fromOutside)
        {
            if (!_floorService.Value.TryFindPath(from, to, _cells))
            {
                throw new InvalidOperationException($"No path from {from} to {to}; the floor plan should have caught this.");
            }

            Vector3 outside = _floor.CellCenter(Plan.Entrance) + _outsideOffset;
            _points.Clear();
            if (fromOutside)
            {
                _points.Add(outside);
            }

            for (int index = 0; index < _cells.Count; index++)
            {
                Vector3 point = _floor.CellCenter(_cells[index]);
                bool isSeat = fromOutside ? index == _cells.Count - 1 : index == 0;
                _points.Add(isSeat ? point + Vector3.up * _seatHeightMetres : point);
            }

            if (!fromOutside)
            {
                _points.Add(outside);
            }
        }

        private FloorCell SeatOf(int table) => Plan.Tables[table].Seat;

        private Vector3 SeatPosition(int table) => _floor.CellCenter(SeatOf(table)) + Vector3.up * _seatHeightMetres;

        // Seated customers face their table.
        private float SeatYaw(int table) => YawAlong(_floor.AreaCenter(Plan.Tables[table].Footprint) - SeatPosition(table));

        private static float YawAlong(Vector3 direction) => Mathf.Atan2(direction.x, direction.z) * Mathf.Rad2Deg;

        private CustomerView CreateCustomer()
        {
            CustomerView customer = Instantiate(_customerPrefab, transform);
            int maxWaypoints = Plan.Columns * Plan.Rows + PointsOutsideTheFloor;
            customer.Setup(_feel.Cat, maxWaypoints, _camera.transform.rotation, _leaveAfterEating, _releaseCustomer);
            return customer;
        }

        private void ReleaseCustomer(CustomerView customer) => _pool.Release(customer);
    }
}
