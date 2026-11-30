namespace SushiPanic.Game
{
    /// <summary>Physics layers used by gameplay. Editor setup names them in the project's TagManager.</summary>
    public static class GameLayers
    {
        public const int Interactable = 6;
        public const string InteractableName = "Interactable";
        public const int InteractableMask = 1 << Interactable;
    }
}
