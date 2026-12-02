using System.Collections.Generic;

namespace TutorialKit.Tests
{
    /// <summary>A stage that remembers what the steps asked it to show, so tests can check it.</summary>
    internal sealed class FakeStage : ITutorialStage
    {
        private bool _isContinueRequested;

        public InputPolicy Policy { get; private set; }
        public ITutorialTarget Allowed { get; private set; }
        public DialogueLine? Dialogue { get; private set; }
        public PointerGesture? Gesture { get; private set; }
        public ITutorialTarget PointerTarget { get; private set; }
        public ITutorialTarget DragTo { get; private set; }
        public List<string> Revealed { get; } = new List<string>();

        /// <summary>The player taps the dialogue.</summary>
        public void Tap() => _isContinueRequested = true;

        public void SetInput(InputPolicy policy, ITutorialTarget allowed = null)
        {
            Policy = policy;
            Allowed = allowed;
        }

        public void ShowDialogue(DialogueLine line) => Dialogue = line;

        public void HideDialogue() => Dialogue = null;

        public bool ConsumeContinue()
        {
            bool isRequested = _isContinueRequested;
            _isContinueRequested = false;
            return isRequested;
        }

        public void ShowPointer(PointerGesture gesture, ITutorialTarget target, ITutorialTarget dragTo = null)
        {
            Gesture = gesture;
            PointerTarget = target;
            DragTo = dragTo;
        }

        public void HidePointer()
        {
            Gesture = null;
            PointerTarget = null;
            DragTo = null;
        }

        public void Reveal(string feature) => Revealed.Add(feature);
    }
}
