using UnityEngine;

namespace SushiPanic.Game.Furniture
{
    /// <summary>What edit mode does when the player touches a piece. Pieces only report the touches.</summary>
    public interface IFurnitureEditor
    {
        void OnFurnitureTapped(FurnitureView piece);
        void OnFurnitureDragBegin(FurnitureView piece, Ray ray);
        void OnFurnitureDrag(FurnitureView piece, Ray ray);
        void OnFurnitureDragEnd(FurnitureView piece, Ray ray, bool cancelled);
    }
}
