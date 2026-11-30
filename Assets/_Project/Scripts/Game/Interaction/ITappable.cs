namespace SushiPanic.Game.Interaction
{
    /// <summary>A world object that reacts to a tap (stations, customers...). Needs a collider on the Interactable layer.</summary>
    public interface ITappable
    {
        void OnTapped();
    }
}
