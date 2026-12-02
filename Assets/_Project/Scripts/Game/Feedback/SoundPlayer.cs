using UnityEngine;

namespace SushiPanic.Game.Feedback
{
    /// <summary>
    /// Plays the feedback sounds on a few pooled voices, the oldest one taken over when all are busy. Plays allocate
    /// nothing, so they are safe in the middle of a drag or a merge.
    /// </summary>
    public sealed class SoundPlayer : MonoBehaviour
    {
        [SerializeField] private SoundBank _bank;
        [Tooltip("Sounds that can overlap.")]
        [SerializeField, Min(1)] private int _voices = 8;

        private AudioSource[] _sources;
        private int _next;

        public bool IsMuted { get; set; }

        /// <param name="pitch">On top of the cue's random variance, such as a rising merge combo.</param>
        public void Play(SoundCue cue, float pitch = 1f)
        {
            if (IsMuted)
            {
                return;
            }

            SoundBank.Sound sound = _bank[cue];
            AudioSource source = _sources[_next];
            _next = (_next + 1) % _sources.Length;
            source.clip = sound.Clip;
            source.volume = sound.Volume;
            source.pitch = pitch * (1f + Random.Range(-sound.PitchVariance, sound.PitchVariance));
            source.Play();
        }

        private void Awake()
        {
            _sources = new AudioSource[_voices];
            for (int voice = 0; voice < _voices; voice++)
            {
                AudioSource source = gameObject.AddComponent<AudioSource>();
                source.playOnAwake = false;
                source.spatialBlend = 0f;
                _sources[voice] = source;
            }
        }
    }
}
