using UnityEngine;

namespace SushiPanic.Game.Feedback
{
    /// <summary>
    /// Merges in quick succession make a combo: each one sounds a step higher than the last (spec §12, "pitch rises
    /// on quick merge combos"), up to a ceiling, and a pause starts the run again from the bottom.
    /// </summary>
    public struct MergeCombo
    {
        private readonly float _windowSeconds;
        private readonly int _maxSteps;
        private readonly float _stepSemitones;
        private float _lastMergeTime;
        private int _steps;
        private bool _hasMerged;

        public MergeCombo(float windowSeconds, int maxSteps, float stepSemitones)
        {
            _windowSeconds = windowSeconds;
            _maxSteps = maxSteps;
            _stepSemitones = stepSemitones;
            _lastMergeTime = 0f;
            _steps = 0;
            _hasMerged = false;
        }

        /// <summary>Counts a merge at <paramref name="time"/> and returns its pitch, 1 for the first of a run.</summary>
        public float Next(float time)
        {
            bool isQuick = _hasMerged && time - _lastMergeTime <= _windowSeconds;
            _steps = isQuick ? Mathf.Min(_steps + 1, _maxSteps) : 0;
            _lastMergeTime = time;
            _hasMerged = true;
            return Mathf.Pow(2f, _steps * _stepSemitones / 12f);
        }
    }
}
