using System;
using SushiPanic.Domain.Board;
using SushiPanic.Game.Feedback;
using SushiPanic.Game.UI;
using UnityEngine;

namespace SushiPanic.Game.Board
{
    /// <summary>
    /// Turns a drag into a board drop (spec §4). While the finger moves, it keeps the item on the board and hints at
    /// what a drop would do; on release it asks <see cref="IBoardService"/> to decide. Moves, merges, swaps and sales
    /// come back as board events that <see cref="BoardView"/> animates; only refusals are animated here.
    /// </summary>
    public sealed class ItemDragHandler : IItemDragHandler
    {
        private const int NoCell = -1;

        private readonly BoardGrid _grid;
        private readonly SellBinView _sellBin;
        private readonly IBoardService _board;
        private readonly BoardView _views;
        private readonly GatePromptView _gatePrompt;
        private readonly ItemFeel _feel;
        private readonly IItemFeedback _feedback;
        private readonly BoardDragConfinement _confinement;

        private int _hoveredCell = NoCell;
        private bool _isOverSellBin;

        public ItemDragHandler(BoardGrid grid, SellBinView sellBin, IBoardService board, BoardView views,
            GatePromptView gatePrompt, ItemFeel feel, IItemFeedback feedback)
        {
            _grid = grid != null ? grid : throw new ArgumentNullException(nameof(grid));
            _sellBin = sellBin != null ? sellBin : throw new ArgumentNullException(nameof(sellBin));
            _board = board ?? throw new ArgumentNullException(nameof(board));
            _views = views != null ? views : throw new ArgumentNullException(nameof(views));
            _gatePrompt = gatePrompt != null ? gatePrompt : throw new ArgumentNullException(nameof(gatePrompt));
            _feel = feel ?? throw new ArgumentNullException(nameof(feel));
            _feedback = feedback ?? throw new ArgumentNullException(nameof(feedback));
            _confinement = new BoardDragConfinement(grid.SurfaceRect, grid.CellSize * 0.5f);
        }

        public void OnItemPressed(ItemView item)
        {
            item.Lift();
            PulseMatches(item);
            _feedback.OnItemPicked();
        }

        public void OnItemReleased(ItemView item) => item.SettleHome();

        public void OnItemDragBegin(ItemView item, Ray ray)
        {
            item.Lift();
            Vector2 home = ToPlane(item.Home);
            _confinement.Begin(home, TryGetFinger(ray, out Vector2 finger) ? finger : home);
            _hoveredCell = item.Cell;
            FollowFinger(item);
        }

        public void OnItemDrag(ItemView item, Ray ray)
        {
            if (TryGetFinger(ray, out Vector2 finger))
            {
                _confinement.MoveFinger(finger);
                FollowFinger(item);
            }

            SetOverSellBin(_sellBin.Contains(ray));
            HintAtHoveredCell(item);
        }

        public void OnItemDragEnd(ItemView item, Ray ray, bool cancelled)
        {
            SetOverSellBin(false);
            _hoveredCell = NoCell;
            if (cancelled)
            {
                item.SettleHome();
                return;
            }

            DropTarget target = TargetUnder(ray);
            switch (_board.Drop(item.Cell, target))
            {
                case DropOutcome.Returned:
                    item.SettleHome();
                    _feedback.OnItemReturned();
                    break;

                case DropOutcome.GateLocked:
                    RefuseForGate(item, target.Cell);
                    break;
            }
        }

        // The finger decides a sale, since the item stays on the board; otherwise the item decides the cell.
        private DropTarget TargetUnder(Ray ray)
        {
            if (_sellBin.Contains(ray))
            {
                return DropTarget.SellBin;
            }

            return _grid.TryGetCellIndex(ItemOnSurface(), out int cell) ? DropTarget.OnCell(cell) : DropTarget.Nowhere;
        }

        private void RefuseForGate(ItemView item, int targetCell)
        {
            item.SettleHome();
            item.ShakeNo();
            if (_views.TryGetView(targetCell, out ItemView target))
            {
                target.ShakeNo();
            }

            _feedback.OnGateLocked();
            _gatePrompt.Open(item.Cell, targetCell);
        }

        private void PulseMatches(ItemView item)
        {
            for (int cell = 0; cell < _board.Board.CellCount; cell++)
            {
                if (cell != item.Cell && _views.TryGetView(cell, out ItemView other) && WouldMerge(item.Cell, cell))
                {
                    other.Pulse(_feel.MatchPulseImpulse);
                }
            }
        }

        private void HintAtHoveredCell(ItemView item)
        {
            if (!_grid.TryGetCellIndex(ItemOnSurface(), out int cell) || cell == _hoveredCell)
            {
                return;
            }

            _hoveredCell = cell;
            if (cell != item.Cell && _views.TryGetView(cell, out ItemView target) && WouldMerge(item.Cell, cell))
            {
                target.Pulse(_feel.HoverWobbleImpulse);
                _feedback.OnMergeHovered(_grid.GetCellCenter(cell));
            }
        }

        // An item behind an unbought gate is a match too: buying the ingredient merges them.
        private bool WouldMerge(int fromCell, int intoCell)
        {
            DropOutcome outcome = _board.PreviewDrop(fromCell, DropTarget.OnCell(intoCell));
            return outcome == DropOutcome.Merged || outcome == DropOutcome.GateLocked;
        }

        private void SetOverSellBin(bool isOver)
        {
            if (isOver != _isOverSellBin)
            {
                _isOverSellBin = isOver;
                _sellBin.SetHovered(isOver);
            }
        }

        private void FollowFinger(ItemView item)
        {
            Vector3 surface = ItemOnSurface();
            item.Follow(surface + Vector3.up * _feel.LiftMetres);
        }

        private Vector3 ItemOnSurface()
        {
            Vector2 item = _confinement.ItemPosition;
            return new Vector3(item.x, _grid.SurfaceHeight, item.y);
        }

        private bool TryGetFinger(Ray ray, out Vector2 finger)
        {
            bool hit = _grid.TryRaycastSurface(ray, out Vector3 point);
            finger = ToPlane(point);
            return hit;
        }

        private static Vector2 ToPlane(Vector3 world) => new Vector2(world.x, world.z);
    }
}
