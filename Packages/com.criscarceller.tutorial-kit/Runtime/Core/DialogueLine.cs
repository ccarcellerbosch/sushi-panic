namespace TutorialKit
{
    /// <summary>A line of dialogue as the stage shows it.</summary>
    public readonly struct DialogueLine
    {
        public DialogueLine(string text, TutorialSpeaker speaker, DialoguePlacement placement, bool waitsForTap)
        {
            Text = text;
            Speaker = speaker;
            Placement = placement;
            WaitsForTap = waitsForTap;
        }

        public string Text { get; }

        /// <summary>Who says it, with a portrait and a name; null for a plain caption.</summary>
        public TutorialSpeaker Speaker { get; }

        public DialoguePlacement Placement { get; }

        /// <summary>True for dialogue the player taps through; false for a caption that sits beside a pointer.</summary>
        public bool WaitsForTap { get; }
    }
}
