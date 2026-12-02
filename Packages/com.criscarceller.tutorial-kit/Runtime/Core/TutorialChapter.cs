using System;
using System.Collections.Generic;

namespace TutorialKit
{
    /// <summary>
    /// A run of steps that is saved as a whole: a chapter interrupted by quitting the app starts over from its first
    /// step, so each one should make sense from the top. The builder methods add the kit's steps; <see cref="Add"/>
    /// takes any other.
    /// </summary>
    public sealed class TutorialChapter
    {
        private readonly List<TutorialStep> _steps = new List<TutorialStep>();
        private readonly Func<bool> _startsWhen;

        internal TutorialChapter(string id, Func<bool> startsWhen)
        {
            Id = id;
            _startsWhen = startsWhen;
        }

        public string Id { get; }
        public IReadOnlyList<TutorialStep> Steps => _steps;

        /// <summary>Whether the chapter may begin now. Checked every frame while it is the next one, so keep it cheap.</summary>
        public bool CanStart => _startsWhen == null || _startsWhen();

        public TutorialChapter Add(TutorialStep step)
        {
            _steps.Add(step ?? throw new ArgumentNullException(nameof(step)));
            return this;
        }

        /// <summary>A line the player taps through; with a speaker, their portrait and name show beside it.</summary>
        public TutorialChapter Dialogue(string text, TutorialSpeaker speaker = null) => Add(new DialogueStep(text, speaker));

        /// <summary>Points at the target and lets only it take touches until the goal is met.</summary>
        public TutorialChapter Point(ITutorialTarget target, Func<bool> until, string caption = null, TutorialSpeaker speaker = null) =>
            Add(new PointerStep(target, new StepGoal(until)) { Caption = caption, Speaker = speaker });

        public TutorialChapter Point(ITutorialTarget target, TutorialTrigger until, string caption = null, TutorialSpeaker speaker = null) =>
            Add(new PointerStep(target, new StepGoal(until)) { Caption = caption, Speaker = speaker });

        /// <summary>Mimes a drag from one target to another; only touches on the first one go through.</summary>
        public TutorialChapter Drag(ITutorialTarget from, ITutorialTarget to, Func<bool> until, string caption = null,
            TutorialSpeaker speaker = null) =>
            Add(new PointerStep(from, to, new StepGoal(until)) { Caption = caption, Speaker = speaker });

        public TutorialChapter Drag(ITutorialTarget from, ITutorialTarget to, TutorialTrigger until, string caption = null,
            TutorialSpeaker speaker = null) =>
            Add(new PointerStep(from, to, new StepGoal(until)) { Caption = caption, Speaker = speaker });

        /// <summary>Waits for something to happen in the game, with an optional caption; the game stays playable.</summary>
        public TutorialChapter WaitFor(Func<bool> until, string caption = null) =>
            Add(new WaitStep(new StepGoal(until)) { Caption = caption });

        public TutorialChapter WaitFor(TutorialTrigger until, string caption = null) =>
            Add(new WaitStep(new StepGoal(until)) { Caption = caption });

        /// <summary>Shows features hidden until now, and remembers they are shown.</summary>
        public TutorialChapter Reveal(params string[] features) => Add(new RevealStep(features));

        /// <summary>A pause, for an animation to play out; touches are held meanwhile.</summary>
        public TutorialChapter Delay(float seconds) => Add(new DelayStep(seconds));

        /// <summary>Runs game code at this point, such as closing a panel or moving the camera.</summary>
        public TutorialChapter Do(Action action) => Add(new ActionStep(action));
    }
}
