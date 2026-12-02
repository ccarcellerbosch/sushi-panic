using System;
using System.Collections.Generic;
using UnityEngine;

namespace SushiPanic.Game.Feedback
{
    /// <summary>
    /// One clip per <see cref="SoundCue"/>, with its volume and how much its pitch varies, so repeated sounds don't
    /// grate. The clips are synthesised by the scene builder; <see cref="Validate"/> checks every cue has one.
    /// </summary>
    [CreateAssetMenu(menuName = "Sushi Panic/Sound Bank", fileName = "SoundBank")]
    public sealed class SoundBank : ScriptableObject
    {
        [Tooltip("In SoundCue order.")]
        [SerializeField] private Sound[] _sounds = Array.Empty<Sound>();

        public int Count => _sounds.Length;

        public Sound this[SoundCue cue] => _sounds[(int)cue];

        public IReadOnlyList<string> Validate()
        {
            var problems = new List<string>();
            int cues = Enum.GetValues(typeof(SoundCue)).Length;
            if (_sounds.Length != cues)
            {
                problems.Add($"{_sounds.Length} sounds here, {cues} cues. Rebuild the scene.");
                return problems;
            }

            for (int cue = 0; cue < cues; cue++)
            {
                if (_sounds[cue].Clip == null)
                {
                    problems.Add($"No clip for {(SoundCue)cue}. Rebuild the scene.");
                }
            }

            return problems;
        }

        [Serializable]
        public struct Sound
        {
            [SerializeField] private AudioClip _clip;
            [SerializeField, Range(0f, 1f)] private float _volume;
            [Tooltip("Random pitch change, up and down, on every play.")]
            [SerializeField, Range(0f, 0.5f)] private float _pitchVariance;

            public Sound(AudioClip clip, float volume, float pitchVariance)
            {
                _clip = clip;
                _volume = volume;
                _pitchVariance = pitchVariance;
            }

            public AudioClip Clip => _clip;
            public float Volume => _volume;
            public float PitchVariance => _pitchVariance;
        }
    }
}
