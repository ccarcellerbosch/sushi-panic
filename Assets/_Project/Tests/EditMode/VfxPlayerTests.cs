using NUnit.Framework;
using SushiPanic.Game.Feedback;
using UnityEditor;
using UnityEngine;

namespace SushiPanic.Tests.EditMode
{
    /// <summary>
    /// Effects play on merges and drags, so a burst must cost no garbage (spec §14). What the particles look like is
    /// checked in play mode: outside it, a system's particle count isn't reliable.
    /// </summary>
    public sealed class VfxPlayerTests
    {
        private GameObject _root;
        private VfxPlayer _player;
        private ParticleSystem _puff;

        [SetUp]
        public void SetUp()
        {
            _root = new GameObject("VFX");
            _puff = new GameObject("Puff").AddComponent<ParticleSystem>();
            _puff.transform.SetParent(_root.transform);
            ParticleSystem.MainModule main = _puff.main;
            main.playOnAwake = false;
            main.simulationSpace = ParticleSystemSimulationSpace.World;

            _player = _root.AddComponent<VfxPlayer>();
            int cues = System.Enum.GetValues(typeof(VfxCue)).Length;
            var serialized = new SerializedObject(_player);
            SerializedProperty effects = serialized.FindProperty("_effects");
            SerializedProperty counts = serialized.FindProperty("_counts");
            effects.arraySize = cues;
            counts.arraySize = cues;
            for (int cue = 0; cue < cues; cue++)
            {
                effects.GetArrayElementAtIndex(cue).objectReferenceValue = _puff;
                counts.GetArrayElementAtIndex(cue).intValue = 4;
            }

            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(_root);

        [Test]
        public void ABurst_AllocatesNothing()
        {
            NoAllocation.Assert(() => _player.Play(VfxCue.Puff, Vector3.zero));
        }
    }
}
