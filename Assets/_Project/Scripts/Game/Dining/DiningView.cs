using System;
using System.Collections.Generic;
using SushiPanic.Domain.Board;
using SushiPanic.Domain.Floor;
using SushiPanic.Domain.Orders;
using SushiPanic.Domain.Services;
using SushiPanic.Feel;
using SushiPanic.Game.Dishes;
using SushiPanic.Game.Feedback;
using SushiPanic.Game.UI;
using UnityEngine;

namespace SushiPanic.Game.Dining
{
    /// <summary>
    /// Mirrors the customers of <see cref="IOrderService"/> (spec §7). One pooled <see cref="CustomerView"/> per dish
    /// walks from the door to a seat along a domain path; once the whole group sits, the table's
    /// <see cref="OrderBubble"/> shows the order and which dishes are ready. Tapping it serves the table, or says
    /// what is missing.
    /// </summary>
    public sealed class DiningView : MonoBehaviour
    {
        private const string MissingDishesMessage = "Some dishes are missing!";

        // Customers who are leaving still walk while the next ones come in, so the pool holds two groups per table.
        private const int GroupsPerTable = 2;

        // A path is at most every cell once, plus the points outside the door at each end.
        private const int PointsOutsideTheFloor = 2;

        [SerializeField] private DiningFloor _floor;
        [SerializeField] private CustomerView _customerPrefab;
        [Tooltip("One per table slot, in slot order. Each moves above its table when customers come.")]
        [SerializeField] private OrderBubble[] _bubbles = Array.Empty<OrderBubble>();
        [Tooltip("High enough to clear the face of the customer seated behind the table.")]
        [SerializeField, Min(0f)] private float _bubbleHeightMetres = 2f;
        [SerializeField] private DishCatalogue _dishes;
        [SerializeField] private FeelConfig _feel;
        [SerializeField] private VfxPlayer _vfx;
        [Tooltip("Shows that dishes are missing when a bubble is tapped too early.")]
        [SerializeField] private MessageToastView _toast;
        [Tooltip("Order bubbles face it.")]
        [SerializeField] private Camera _camera;
        [Tooltip("Coats, given to customers in turn (spec §11).")]
        [SerializeField] private Mesh[] _coats = Array.Empty<Mesh>();
        [Tooltip("Always the same for VIPs: white, so their sunglasses show.")]
        [SerializeField] private Mesh _vipCoat;
        [Tooltip("Height of the stool top, where a seated customer sits.")]
        [SerializeField, Min(0f)] private float _seatHeightMetres = 0.32f;
        [Tooltip("Where customers appear and vanish, from the entrance cell: outside the door.")]
        [SerializeField] private Vector3 _outsideOffset = new Vector3(1.2f, 0f, 0f);
        [Tooltip("Customers of one group come in one after the other, this far apart.")]
        [SerializeField, Min(0f)] private float _groupStaggerSeconds = 0.6f;

        private readonly LazyService<IOrderService> _orders = new LazyService<IOrderService>();
        private readonly LazyService<IFloorService> _floorService = new LazyService<IFloorService>();
        private readonly LazyService<IBoardService> _board = new LazyService<IBoardService>();

        /// <summary>The customers at each table, by dish: dish n of the order is customer n's.</summary>
        private CustomerView[][] _seated;

        /// <summary>Cats each table still has, from the moment they come in until they are out of the door.</summary>
        private int[] _customersAt;
        private Pool<CustomerView> _pool;
        private List<FloorCell> _cells;
        private List<Vector3> _points;
        private Action<CustomerView> _showOrderOnceSeated;
        private Action<CustomerView> _leaveAfterEating;
        private Action<CustomerView> _releaseCustomer;
        private int _arrivals;

        private FloorPlan Plan => _floorService.Value.Plan;

        /// <summary>Where a served dish flies: the mouth of the customer it is for, wherever the cat is.</summary>
        public Vector3 ServeTarget(ServeDestination destination)
        {
            CustomerView customer = _seated[destination.Table][destination.Dish];
            if (customer == null)
            {
                throw new InvalidOperationException(
                    $"No customer view waits for dish {destination.Dish} at table {destination.Table}; the dining view is out of sync.");
            }

            return customer.Mouth;
        }

        /// <summary>Where the table's order bubble floats, once customers have come.</summary>
        public Vector3 BubblePosition(int table) => _bubbles[table].transform.position;

        /// <summary>
        /// True while cats of this table are coming, waiting, eating or walking out. Edit mode leaves such a table
        /// alone, even once its order is served.
        /// </summary>
        public bool HasCustomersAt(int table) => _customersAt[table] > 0;

        private void Awake()
        {
            IOrderService orders = _orders.Value;
            if (_floor.Columns != Plan.Columns || _floor.Rows != Plan.Rows || _bubbles.Length != orders.TableCount)
            {
                throw new InvalidOperationException(
                    $"The scene has a {_floor.Columns}x{_floor.Rows} floor and {_bubbles.Length} order bubbles; the rules want " +
                    $"{Plan.Columns}x{Plan.Rows} and {orders.TableCount}. Rebuild the scene: Sushi Panic/Scene/Rebuild Main Scene.");
            }

            int cells = Plan.Columns * Plan.Rows;
            _seated = new CustomerView[orders.TableCount][];
            _customersAt = new int[orders.TableCount];
            for (int table = 0; table < _seated.Length; table++)
            {
                _seated[table] = new CustomerView[Order.MaxDishes];
            }

            _cells = new List<FloorCell>(cells);
            _points = new List<Vector3>(cells + PointsOutsideTheFloor);
            _showOrderOnceSeated = ShowOrderOnceSeated;
            _leaveAfterEating = Leave;
            _releaseCustomer = ReleaseCustomer;

            Action<int> serveTable = ServeTable;
            Quaternion facingTheCamera = _camera.transform.rotation;
            for (int table = 0; table < _bubbles.Length; table++)
            {
                _bubbles[table].Setup(table, serveTable, facingTheCamera);
            }

            int capacity = orders.TableCount * Order.MaxDishes * GroupsPerTable;
            _pool = new Pool<CustomerView>(CreateCustomer, customer => customer.Activate(), customer => customer.Deactivate(), capacity);
            _pool.Prewarm(capacity);

            orders.OnCustomerArrived += HandleCustomerArrived;
            orders.OnOrderServed += HandleOrderServed;
            orders.OnCustomerLeft += HandleCustomerLeft;

            IBoardService board = _board.Value;
            board.OnItemSpawned += HandleItemSpawned;
            board.OnItemsMerged += HandleItemsMerged;
            board.OnItemSold += HandleItemSold;
            board.OnSaleUndone += HandleSaleUndone;

            // Customers already seated, such as after loading a save, sit down at once.
            for (int table = 0; table < orders.TableCount; table++)
            {
                if (orders.TryGetOrder(table, out Order order))
                {
                    SeatGroup(table, order, walkIn: false);
                }
            }
        }

        private void OnDestroy()
        {
            if (_orders.IsResolved)
            {
                IOrderService orders = _orders.Value;
                orders.OnCustomerArrived -= HandleCustomerArrived;
                orders.OnOrderServed -= HandleOrderServed;
                orders.OnCustomerLeft -= HandleCustomerLeft;
            }

            if (_board.IsResolved)
            {
                IBoardService board = _board.Value;
                board.OnItemSpawned -= HandleItemSpawned;
                board.OnItemsMerged -= HandleItemsMerged;
                board.OnItemSold -= HandleItemSold;
                board.OnSaleUndone -= HandleSaleUndone;
            }
        }

        private void HandleCustomerArrived(int table, Order order) => SeatGroup(table, order, walkIn: true);

        private void HandleOrderServed(int table, Order order, int coins)
        {
            Vector3 above = _bubbles[table].transform.position;
            _vfx.Play(VfxCue.Hearts, above);
            _vfx.Play(VfxCue.Coins, above);
            _bubbles[table].Hide();
            float flight = _feel.Item.ServeArc.DurationSeconds;
            for (int dish = 0; dish < order.Count; dish++)
            {
                TakeSeated(table, dish).ServeDish(flight);
            }

            // Serving took dishes off the board, which may change what the other tables can have.
            RefreshReadiness();
        }

        private void HandleCustomerLeft(int table)
        {
            _bubbles[table].Hide();
            for (int dish = 0; dish < Order.MaxDishes; dish++)
            {
                if (_seated[table][dish] != null)
                {
                    Leave(TakeSeated(table, dish));
                }
            }
        }

        private void HandleItemSpawned(int cell, Item item, BoardPoint origin) => RefreshReadiness();

        private void HandleItemsMerged(int from, int into, Item result) => RefreshReadiness();

        private void HandleItemSold(int cell, Item item, int coins) => RefreshReadiness();

        private void HandleSaleUndone(int cell, Item item) => RefreshReadiness();

        private void ServeTable(int table)
        {
            if (_orders.Value.Serve(table) == ServeOutcome.MissingItems)
            {
                _toast.Show(MissingDishesMessage);
            }
        }

        // The order shows once the whole group has sat down.
        private void ShowOrderOnceSeated(CustomerView customer)
        {
            int table = customer.Table;
            if (!_orders.Value.TryGetOrder(table, out Order order))
            {
                return;
            }

            for (int dish = 0; dish < order.Count; dish++)
            {
                if (!_seated[table][dish].IsSeated)
                {
                    return;
                }
            }

            _bubbles[table].Show(order, _dishes);
            RefreshReadiness();
        }

        // Each dish gets its tick; the bubble lights up once every dish is there.
        private void RefreshReadiness()
        {
            IOrderService orders = _orders.Value;
            for (int table = 0; table < _bubbles.Length; table++)
            {
                if (!orders.TryGetOrder(table, out Order order))
                {
                    continue;
                }

                OrderBubble bubble = _bubbles[table];
                for (int dish = 0; dish < order.Count; dish++)
                {
                    bubble.SetDishReady(dish, orders.IsDishReady(table, dish));
                }

                bubble.SetOrderReady(orders.CanServe(table));
            }
        }

        private void SeatGroup(int table, Order order, bool walkIn)
        {
            TableLayout layout = TableOf(table);
            _bubbles[table].transform.position = _floor.AreaCenter(layout.Footprint) + Vector3.up * _bubbleHeightMetres;
            for (int dish = 0; dish < order.Count; dish++)
            {
                // A VIP sits behind an unturned table, facing the player, so the sunglasses show.
                FloorCell seat = layout.Seats[order.IsVip ? layout.Seats.Count - 1 : dish];
                if (walkIn)
                {
                    FindPath(Plan.Entrance, seat, towardsSeat: true);
                }
                else
                {
                    _points.Clear();
                    _points.Add(SeatPosition(seat));
                }

                CustomerView customer = _pool.Get();
                Mesh coat = order.IsVip ? _vipCoat : _coats[_arrivals++ % _coats.Length];
                customer.Arrive(table, seat, order.IsVip, coat, _points, SeatYaw(layout, seat), dish * _groupStaggerSeconds);
                _seated[table][dish] = customer;
                _customersAt[table]++;
            }
        }

        private void Leave(CustomerView customer)
        {
            FindPath(customer.Seat, Plan.Entrance, towardsSeat: false);
            Vector3 last = _points[_points.Count - 1];
            Vector3 beforeLast = _points[_points.Count - 2];
            customer.Leave(_points, YawAlong(last - beforeLast));
        }

        private CustomerView TakeSeated(int table, int dish)
        {
            CustomerView customer = _seated[table][dish];
            if (customer == null)
            {
                throw new InvalidOperationException($"No customer view sits at table {table} for dish {dish}; the dining view is out of sync.");
            }

            _seated[table][dish] = null;
            return customer;
        }

        /// <summary>
        /// Writes the walk between the door and a seat into <see cref="_points"/>: the domain path through the cells,
        /// the stool top at the seat end, and a point outside the door at the entrance end.
        /// </summary>
        private void FindPath(FloorCell from, FloorCell to, bool towardsSeat)
        {
            if (!_floorService.Value.TryFindPath(from, to, _cells))
            {
                throw new InvalidOperationException($"No path from {from} to {to}; the floor plan should have caught this.");
            }

            Vector3 outside = _floor.CellCenter(Plan.Entrance) + _outsideOffset;
            _points.Clear();
            if (towardsSeat)
            {
                _points.Add(outside);
            }

            for (int index = 0; index < _cells.Count; index++)
            {
                Vector3 point = _floor.CellCenter(_cells[index]);
                bool isSeat = towardsSeat ? index == _cells.Count - 1 : index == 0;
                _points.Add(isSeat ? point + Vector3.up * _seatHeightMetres : point);
            }

            if (!towardsSeat)
            {
                _points.Add(outside);
            }
        }

        private TableLayout TableOf(int table)
        {
            if (!_floorService.Value.TryGetTable(table, out TableLayout layout))
            {
                throw new InvalidOperationException($"Customers came to table slot {table}, which has no table; the dining view is out of sync.");
            }

            return layout;
        }

        private Vector3 SeatPosition(FloorCell seat) => _floor.CellCenter(seat) + Vector3.up * _seatHeightMetres;

        // Seated customers face their table.
        private float SeatYaw(TableLayout table, FloorCell seat) => YawAlong(_floor.AreaCenter(table.Footprint) - SeatPosition(seat));

        private static float YawAlong(Vector3 direction) => Mathf.Atan2(direction.x, direction.z) * Mathf.Rad2Deg;

        private CustomerView CreateCustomer()
        {
            CustomerView customer = Instantiate(_customerPrefab, transform);
            int maxWaypoints = Plan.Columns * Plan.Rows + PointsOutsideTheFloor;
            customer.Setup(_feel.Cat, maxWaypoints, _showOrderOnceSeated, _leaveAfterEating, _releaseCustomer);
            return customer;
        }

        private void ReleaseCustomer(CustomerView customer)
        {
            _customersAt[customer.LastTable]--;
            _pool.Release(customer);
        }
    }
}
