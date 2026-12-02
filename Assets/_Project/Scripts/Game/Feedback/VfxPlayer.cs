using System;
using UnityEngine;

namespace SushiPanic.Game.Feedback
{
    /// <summary>
    /// Plays the particle effects of the feedback matrix: one world-space particle system per <see cref="VfxCue"/>,
    /// which emits a burst wherever it is asked to. One system serves any number of places at once, and a play
    /// allocates nothing. The juice toggle mutes it.
    /// </summary>
    public sealed class VfxPlayer : MonoBehaviour
    {
        [Tooltip("In VfxCue order.")]
        [SerializeField] private ParticleSystem[] _effects = Array.Empty<ParticleSystem>();
        [Tooltip("Particles per burst, in VfxCue order.")]
        [SerializeField] private int[] _counts = Array.Empty<int>();

        public bool IsMuted { get; set; }

        public void Play(VfxCue cue, Vector3 position)
        {
            if (IsMuted)
            {
                return;
            }

            var emit = new ParticleSystem.EmitParams { position = position, applyShapeToPosition = true };
            _effects[(int)cue].Emit(emit, _counts[(int)cue]);
        }

        private void Awake()
        {
            int cues = Enum.GetValues(typeof(VfxCue)).Length;
            if (_effects.Length != cues || _counts.Length != cues || Array.IndexOf(_effects, null) >= 0)
            {
                throw new InvalidOperationException(
                    $"{nameof(VfxPlayer)} needs a particle system and a count for each of the {cues} effects. Rebuild the scene.");
            }
        }
    }
}
