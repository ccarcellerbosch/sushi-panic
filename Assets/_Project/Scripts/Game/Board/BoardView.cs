using System;
using SushiPanic.Domain.Board;
using SushiPanic.Domain.Catalogue;
using SushiPanic.Domain.Gates;
using SushiPanic.Domain.Orders;
using SushiPanic.Domain.Services;
using SushiPanic.Feel;
using SushiPanic.Game.Dining;
using SushiPanic.Game.Dishes;
using SushiPanic.Game.Feedback;
using SushiPanic.Game.UI;
using UnityEngine;

namespace SushiPanic.Game.Board
{
    /// <summary>
    /// Mirrors the domain board in 3D (spec §4): one pooled <see cref="ItemView"/> per occupied cell, animated from
    /// the <see cref="IBoardService"/> events. The domain decides; this only shows what it decided, including which
    /// items a customer is waiting for.
    /// </summary>
    public sealed class BoardView : MonoBehaviour
    {
        // Sold and merged items keep flying for a moment after their cell is free, so the pool needs a few spares.
        private const int ItemsInFlight = 8;

        [SerializeField] private BoardGrid _grid;
        [SerializeField] private SellBinView _sellBin;
        [SerializeField] private GatePromptView _gatePrompt;
        [Tooltip("Hears the picks, hovers and refused drops of a drag.")]
        [SerializeField] private FeedbackDirector _feedback;
        [SerializeField] private VfxPlayer _vfx;
        [Tooltip("Served dishes fly to its customers.")]
        [SerializeField] private DiningView _dining;
        [SerializeField] private ItemView _itemPrefab;
        [SerializeField] private DishCatalogue _dishes;
        [SerializeField] private FeelConfig _feel;
        [Tooltip("Labels face it, and refusals shake along its horizontal.")]
        [SerializeField] private Camera _camera;

        private readonly LazyService<IBoardService> _board = new LazyService<IBoardService>();
        private readonly LazyService<IOrderService> _orders = new LazyService<IOrderService>();
        private readonly LazyService<IGateService> _gates = new LazyService<IGateService>();

        private ItemView[] _views;
        private Pool<ItemView> _pool;
        private ItemDragHandler _dragHandler;
        private Action<ItemView> _releaseView;
        private Quaternion _labelRotation;
        private Vector3 _shakeAxis;

        private ItemFeel Feel => _feel.Item;

        public bool TryGetView(int cell, out ItemView view)
        {
            view = _views[cell];
            return view != null;
        }

        private void Awake()
        {
            IBoardService board = _board.Value;
            Transform cameraTransform = _camera.transform;
            _labelRotation = cameraTransform.rotation;
            _shakeAxis = Vector3.ProjectOnPlane(cameraTransform.right, Vector3.up).normalized;
            _views = new ItemView[board.Board.CellCount];
            _dragHandler = new ItemDragHandler(_grid, _sellBin, board, this, _gatePrompt, Feel, _feedback);
            _releaseView = ReleaseView;

            int capacity = board.Board.CellCount + ItemsInFlight;
            _pool = new Pool<ItemView>(CreateView, view => view.Activate(), view => view.Deactivate(), capacity);
            _pool.Prewarm(capacity);

            board.OnItemSpawned += HandleItemSpawned;
            board.OnItemMoved += HandleItemMoved;
            board.OnItemsMerged += HandleItemsMerged;
            board.OnItemsSwapped += HandleItemsSwapped;
            board.OnItemSold += HandleItemSold;
            board.OnSaleUndone += HandleSaleUndone;
            board.OnItemServed += HandleItemServed;
            _gates.Value.OnGateBought += HandleGateBought;

            IOrderService orders = _orders.Value;
            orders.OnCustomerArrived += HandleCustomerArrived;
            orders.OnOrderServed += HandleOrderServed;
            orders.OnCustomerLeft += HandleCustomerLeft;

            ShowBoard(board.Board);
        }

        private void OnDestroy()
        {
            if (_board.IsResolved)
            {
                IBoardService board = _board.Value;
                board.OnItemSpawned -= HandleItemSpawned;
                board.OnItemMoved -= HandleItemMoved;
                board.OnItemsMerged -= HandleItemsMerged;
                board.OnItemsSwapped -= HandleItemsSwapped;
                board.OnItemSold -= HandleItemSold;
                board.OnSaleUndone -= HandleSaleUndone;
                board.OnItemServed -= HandleItemServed;
            }

            if (_orders.IsResolved)
            {
                IOrderService orders = _orders.Value;
                orders.OnCustomerArrived -= HandleCustomerArrived;
                orders.OnOrderServed -= HandleOrderServed;
                orders.OnCustomerLeft -= HandleCustomerLeft;
            }

            if (_gates.IsResolved)
            {
                _gates.Value.OnGateBought -= HandleGateBought;
            }
        }

        private void HandleGateBought(int chain, GateDefinition gate) => _vfx.Play(VfxCue.Burst, _grid.Center);

        private void ShowBoard(IReadOnlyMergeBoard board)
        {
            for (int cell = 0; cell < board.CellCount; cell++)
            {
                if (board.TryGetItem(cell, out Item item))
                {
                    TakeView(cell, item).PlaceAtHome();
                }
            }
        }

        private void HandleItemSpawned(int cell, Item item, BoardPoint origin)
        {
            Vector3 from = _grid.ToWorld(origin) + Vector3.up * Feel.SpawnHeightMetres;
            TakeView(cell, item).ArcHome(from, Feel.SpawnArc);
        }

        private void HandleItemMoved(int from, int to)
        {
            ItemView view = ViewAt(from);
            _views[from] = null;
            Put(to, view);
            view.SettleHome();
        }

        private void HandleItemsMerged(int from, int into, Item result)
        {
            Vector3 cell = _grid.GetCellCenter(into);
            _vfx.Play(VfxCue.Ring, cell);
            _vfx.Play(VfxCue.Sparkles, cell);

            ItemView merged = ViewAt(from);
            ItemView target = ViewAt(into);
            _views[from] = null;

            merged.Retire(target.Home, Feel.MergePull);
            Show(target, result);
            target.Pop();
        }

        private void HandleItemsSwapped(int first, int second)
        {
            ItemView firstView = ViewAt(first);
            ItemView secondView = ViewAt(second);
            Put(first, secondView);
            Put(second, firstView);
            firstView.SettleHome();
            secondView.SettleHome();
        }

        private void HandleItemSold(int cell, Item item, int coins)
        {
            ItemView view = ViewAt(cell);
            _views[cell] = null;
            view.Retire(_sellBin.Mouth, Feel.SellArc);
            _sellBin.Swallow();
        }

        private void HandleSaleUndone(int cell, Item item) => TakeView(cell, item).ArcHome(_sellBin.Mouth, Feel.SpawnArc);

        private void HandleItemServed(int cell, Item item, ServeDestination destination)
        {
            ItemView view = ViewAt(cell);
            _views[cell] = null;
            view.Retire(_dining.ServeTarget(destination), Feel.ServeArc);
        }

        private void HandleCustomerArrived(int table, Order order) => RefreshWanted();

        private void HandleOrderServed(int table, Order order, int coins) => RefreshWanted();

        private void HandleCustomerLeft(int table) => RefreshWanted();

        // Badges follow both the orders and the dishes: new items appear and merges change what an item is.
        private void RefreshWanted()
        {
            IOrderService orders = _orders.Value;
            foreach (ItemView view in _views)
            {
                if (view != null)
                {
                    view.SetWanted(orders.IsWanted(view.Item));
                }
            }
        }

        private ItemView TakeView(int cell, Item item)
        {
            ItemView view = _pool.Get();
            Show(view, item);
            Put(cell, view);
            return view;
        }

        private void Show(ItemView view, Item item)
        {
            view.Show(item, _dishes.Model(item), _dishes.DishMaterial, !_dishes.HasOwnModel(item));
            view.SetWanted(_orders.Value.IsWanted(item));
        }

        private void Put(int cell, ItemView view)
        {
            _views[cell] = view;
            view.AssignCell(cell, _grid.GetCellCenter(cell));
        }


        private ItemView ViewAt(int cell)
        {
            ItemView view = _views[cell];
            if (view == null)
            {
                throw new InvalidOperationException($"No item view mirrors cell {cell}; the board view is out of sync.");
            }

            return view;
        }

        private ItemView CreateView()
        {
            ItemView view = Instantiate(_itemPrefab, transform);
            view.Setup(Feel, _shakeAxis, _labelRotation, _dragHandler, _releaseView);
            return view;
        }

        private void ReleaseView(ItemView view) => _pool.Release(view);
    }
}
