using System;
using System.Collections.Generic;

namespace TutorialKit
{
    /// <summary>
    /// Plays a <see cref="TutorialScript"/>: chapters in order, each once its start condition holds, and their steps
    /// one after another. A chapter is saved as done when its last step ends; chapters done in an earlier session are
    /// skipped. Plain C#, ticked by <see cref="TutorialDirector"/> or by a test; a tick allocates nothing.
    /// </summary>
    public sealed class TutorialRunner
    {
        private const int NoChapter = -1;

        private readonly IReadOnlyList<TutorialChapter> _chapters;
        private readonly TutorialContext _context;

        // The first chapter not done yet, and the one playing, if any.
        private int _next;
        private int _active = NoChapter;
        private int _step;

        public TutorialRunner(TutorialScript script, ITutorialStage stage, ITutorialProgress progress)
        {
            _chapters = (script ?? throw new ArgumentNullException(nameof(script))).Chapters;
            _context = new TutorialContext(stage, progress);
            SkipChaptersDone();
        }

        public event Action<TutorialChapter> OnChapterStarted;
        public event Action<TutorialChapter> OnChapterCompleted;

        public bool IsFinished => _active == NoChapter && _next >= _chapters.Count;

        /// <summary>The chapter playing now; null between chapters.</summary>
        public TutorialChapter ActiveChapter => _active == NoChapter ? null : _chapters[_active];

        public TutorialStep ActiveStep => _active == NoChapter ? null : _chapters[_active].Steps[_step];

        public void Tick(float deltaTime)
        {
            if (_active == NoChapter && !TryStartNextChapter())
            {
                return;
            }

            IReadOnlyList<TutorialStep> steps = _chapters[_active].Steps;
            while (steps[_step].Tick(_context, deltaTime))
            {
                steps[_step].Exit(_context);
                _step++;
                if (_step == steps.Count)
                {
                    CompleteChapter();
                    return;
                }

                // The frame's time went to the step that ended; the next one only gets to check its goal.
                deltaTime = 0f;
                steps[_step].Enter(_context);
            }
        }

        private bool TryStartNextChapter()
        {
            SkipChaptersDone();
            if (_next >= _chapters.Count || !_chapters[_next].CanStart)
            {
                return false;
            }

            _active = _next;
            _step = 0;
            TutorialChapter chapter = _chapters[_active];
            OnChapterStarted?.Invoke(chapter);
            if (chapter.Steps.Count == 0)
            {
                CompleteChapter();
                return false;
            }

            chapter.Steps[0].Enter(_context);
            return true;
        }

        private void CompleteChapter()
        {
            TutorialChapter chapter = _chapters[_active];
            _context.Progress.MarkChapterDone(chapter.Id);
            _active = NoChapter;
            _next++;
            OnChapterCompleted?.Invoke(chapter);
        }

        private void SkipChaptersDone()
        {
            while (_next < _chapters.Count && _context.Progress.IsChapterDone(_chapters[_next].Id))
            {
                _next++;
            }
        }
    }
}
