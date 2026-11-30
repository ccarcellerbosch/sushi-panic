using UnityEngine;

namespace SushiPanic.Game.Interaction
{
    /// <summary>Finds what is under a screen position. Abstracted so gesture routing is testable without physics.</summary>
    public interface IWorldPicker
    {
        PickResult Pick(Vector2 screenPosition);

        Ray ScreenRay(Vector2 screenPosition);
    }
}
