using UnityEngine;

namespace SushiPanic.Game.Board
{
    /// <summary>
    /// Decides what dragging an item means on the board. Every <see cref="ItemView"/> forwards its gesture callbacks
    /// here, so the views stay dumb and one object owns the drag rules. Same call contract as the gesture router's
    /// <see cref="Interaction.IDraggable"/>.
    /// </summary>
    public interface IItemDragHandler
    {
        void OnItemPressed(ItemView item);
        void OnItemReleased(ItemView item);
        void OnItemDragBegin(ItemView item, Ray ray);
        void OnItemDrag(ItemView item, Ray ray);
        void OnItemDragEnd(ItemView item, Ray ray, bool cancelled);
    }
}
