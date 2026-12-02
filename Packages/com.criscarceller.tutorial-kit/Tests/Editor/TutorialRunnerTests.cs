using System;
using NUnit.Framework;
using UnityEngine;

namespace TutorialKit.Tests
{
    /// <summary>How a script plays: chapters in order and saved as they end, steps one after another.</summary>
    public sealed class TutorialRunnerTests
    {
        private const float Frame = 1f / 60f;

        private FakeStage _stage;
        private TutorialProgress _progress;
        private TutorialScript _script;

        [SetUp]
        public void SetUp()
        {
            _stage = new FakeStage();
            _progress = new TutorialProgress();
            _script = new TutorialScript();
        }

        [Test]
        public void Chapters_RunInOrder_AndEachIsSavedWhenItsLastStepEnds()
        {
            var first = new TutorialTrigger();
            var second = new TutorialTrigger();
            _script.Chapter("first").WaitFor(first);
            _script.Chapter("second").WaitFor(second);
            TutorialRunner runner = Start();

            Assert.That(runner.ActiveChapter.Id, Is.EqualTo("first"));
            first.Fire();
            runner.Tick(Frame);
            Assert.That(_progress.IsChapterDone("first"), Is.True);
            Assert.That(_progress.IsChapterDone("second"), Is.False);

            runner.Tick(Frame);
            Assert.That(runner.ActiveChapter.Id, Is.EqualTo("second"));
            second.Fire();
            runner.Tick(Frame);
            Assert.That(runner.IsFinished, Is.True);
        }

        [Test]
        public void AChapter_WaitsForItsStartCondition()
        {
            bool isReady = false;
            _script.Chapter("later", startsWhen: () => isReady).Dialogue("Now!");
            TutorialRunner runner = Start();

            Assert.That(runner.ActiveChapter, Is.Null);
            Assert.That(_stage.Dialogue, Is.Null);

            isReady = true;
            runner.Tick(Frame);
            Assert.That(runner.ActiveChapter.Id, Is.EqualTo("later"));
        }

        [Test]
        public void ChaptersDoneInAnEarlierSession_AreSkipped()
        {
            _script.Chapter("done").Dialogue("Seen it.");
            _script.Chapter("next").Dialogue("New!");
            _progress.MarkChapterDone("done");

            TutorialRunner runner = Start();

            Assert.That(runner.ActiveChapter.Id, Is.EqualTo("next"));
        }

        [Test]
        public void ATutorialWithEveryChapterDone_IsFinishedFromTheStart()
        {
            _script.Chapter("done").Dialogue("Seen it.");
            _progress.MarkChapterDone("done");

            var runner = new TutorialRunner(_script, _stage, _progress);
            runner.Tick(Frame);

            Assert.That(runner.IsFinished, Is.True);
            Assert.That(_stage.Dialogue, Is.Null);
        }

        [Test]
        public void InstantSteps_RunInTheSameFrame()
        {
            bool hasRun = false;
            _script.Chapter("reveal").Reveal("shop").Do(() => hasRun = true).WaitFor(new TutorialTrigger());

            TutorialRunner runner = Start();

            Assert.That(_stage.Revealed, Is.EqualTo(new[] { "shop" }));
            Assert.That(_progress.IsRevealed("shop"), Is.True);
            Assert.That(hasRun, Is.True);
            Assert.That(runner.ActiveStep, Is.TypeOf<WaitStep>());
        }

        [Test]
        public void ADialogue_HoldsEveryTouch_AndMovesOnWithATap()
        {
            var chef = new TutorialSpeaker("Chef", null);
            _script.Chapter("hello").Dialogue("Hello!", chef);
            TutorialRunner runner = Start();

            Assert.That(_stage.Policy, Is.EqualTo(InputPolicy.BlockAll));
            Assert.That(_stage.Dialogue?.Text, Is.EqualTo("Hello!"));
            Assert.That(_stage.Dialogue?.Speaker, Is.SameAs(chef));
            Assert.That(_stage.Dialogue?.WaitsForTap, Is.True);

            runner.Tick(Frame);
            Assert.That(runner.IsFinished, Is.False, "nobody tapped");

            _stage.Tap();
            runner.Tick(Frame);
            Assert.That(runner.IsFinished, Is.True);
            Assert.That(_stage.Dialogue, Is.Null);
            Assert.That(_stage.Policy, Is.EqualTo(InputPolicy.Free));
        }

        [Test]
        public void APointer_LetsOnlyItsTargetThrough_UntilItsGoalIsMet()
        {
            bool isDone = false;
            ITutorialTarget button = new CustomTarget(NoRect);
            _script.Chapter("tap").Point(button, () => isDone, "Tap it");
            TutorialRunner runner = Start();

            Assert.That(_stage.Policy, Is.EqualTo(InputPolicy.TargetOnly));
            Assert.That(_stage.Allowed, Is.SameAs(button));
            Assert.That(_stage.Gesture, Is.EqualTo(PointerGesture.Tap));
            Assert.That(_stage.Dialogue?.Text, Is.EqualTo("Tap it"));
            Assert.That(_stage.Dialogue?.WaitsForTap, Is.False, "a caption sits beside the pointer");

            isDone = true;
            runner.Tick(Frame);
            Assert.That(runner.IsFinished, Is.True);
            Assert.That(_stage.PointerTarget, Is.Null);
            Assert.That(_stage.Policy, Is.EqualTo(InputPolicy.Free));
        }

        [Test]
        public void ADrag_GoesFromOneTargetToTheOther_AndOnlyTheFirstTakesTouches()
        {
            ITutorialTarget from = new CustomTarget(NoRect);
            ITutorialTarget to = new CustomTarget(NoRect);
            _script.Chapter("drag").Drag(from, to, new TutorialTrigger());

            Start();

            Assert.That(_stage.Gesture, Is.EqualTo(PointerGesture.Drag));
            Assert.That(_stage.PointerTarget, Is.SameAs(from));
            Assert.That(_stage.DragTo, Is.SameAs(to));
            Assert.That(_stage.Allowed, Is.SameAs(from));
        }

        [Test]
        public void AStepWaitingForATrigger_IgnoresFiresFromBeforeItStarted()
        {
            var served = new TutorialTrigger();
            served.Fire();
            _script.Chapter("serve").WaitFor(served);
            TutorialRunner runner = Start();

            runner.Tick(Frame);
            Assert.That(runner.IsFinished, Is.False);

            served.Fire();
            runner.Tick(Frame);
            Assert.That(runner.IsFinished, Is.True);
        }

        [Test]
        public void ADelay_HoldsTouches_ForItsSeconds()
        {
            _script.Chapter("pause").Delay(1f);
            TutorialRunner runner = Start();

            runner.Tick(0.5f);
            Assert.That(_stage.Policy, Is.EqualTo(InputPolicy.BlockAll));
            Assert.That(runner.IsFinished, Is.False);

            runner.Tick(0.6f);
            Assert.That(runner.IsFinished, Is.True);
            Assert.That(_stage.Policy, Is.EqualTo(InputPolicy.Free));
        }

        [Test]
        public void TheRunner_TellsWhenAChapterStartsAndEnds()
        {
            var trigger = new TutorialTrigger();
            _script.Chapter("only").WaitFor(trigger);
            var runner = new TutorialRunner(_script, _stage, _progress);
            string started = null;
            string completed = null;
            runner.OnChapterStarted += chapter => started = chapter.Id;
            runner.OnChapterCompleted += chapter => completed = chapter.Id;

            runner.Tick(Frame);
            trigger.Fire();
            runner.Tick(Frame);

            Assert.That(started, Is.EqualTo("only"));
            Assert.That(completed, Is.EqualTo("only"));
        }

        [Test]
        public void TwoChaptersWithTheSameId_AreRefused()
        {
            _script.Chapter("twice");

            Assert.That(() => _script.Chapter("twice"), Throws.ArgumentException);
        }

        [Test]
        public void Ticking_AllocatesNothing()
        {
            bool isDone = false;
            _script.Chapter("tap").Point(new CustomTarget(NoRect), () => isDone, "Tap it");
            TutorialRunner runner = Start();
            runner.Tick(Frame);

            long before = GC.GetAllocatedBytesForCurrentThread();
            for (int frame = 0; frame < 100; frame++)
            {
                runner.Tick(Frame);
            }

            Assert.That(GC.GetAllocatedBytesForCurrentThread() - before, Is.Zero);
        }

        private TutorialRunner Start()
        {
            var runner = new TutorialRunner(_script, _stage, _progress);
            runner.Tick(Frame);
            return runner;
        }

        private static bool NoRect(out Rect rect)
        {
            rect = default;
            return false;
        }
    }
}
