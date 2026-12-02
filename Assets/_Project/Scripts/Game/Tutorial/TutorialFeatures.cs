namespace SushiPanic.Game.Tutorial
{
    /// <summary>
    /// The features the tutorial hides until it gets to them. The ids are saved, so they never change; the scene
    /// builder tags the objects of each feature with them.
    /// </summary>
    public static class TutorialFeatures
    {
        /// <summary>The + signs over the stations, which open their panels: upgrades and unlocks.</summary>
        public const string StationPanels = "station-panels";

        public const string Shop = "shop";

        /// <summary>The button that rearranges the furniture.</summary>
        public const string Edit = "edit";
    }
}
