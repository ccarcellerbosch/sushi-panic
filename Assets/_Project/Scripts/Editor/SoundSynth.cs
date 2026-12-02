using System;
using System.IO;
using SushiPanic.Game.Feedback;
using UnityEditor;
using UnityEngine;

namespace SushiPanic.Editor
{
    /// <summary>
    /// Synthesises the feedback sounds of spec §12 from sine waves, harmonics and noise, and saves them as WAV clips
    /// with the <see cref="SoundBank"/> that plays them. Like the rest of the kit, they are made by code: soft,
    /// short and toy-like, and any of them can later be swapped for a recorded one.
    /// </summary>
    internal static class SoundSynth
    {
        private const string Folder = "Assets/_Project/Audio";
        private const string BankPath = "Assets/_Project/Settings/SoundBank.asset";
        private const int Rate = 32000;
        private const float Peak = 0.8f;

        private static readonly System.Random Noise = new System.Random(2026);
        private static readonly float[] FanfareNotes = { 523.25f, 659.26f, 783.99f, 1046.5f };

        public static SoundBank CreateBank()
        {
            // In SoundCue order: clip, volume, pitch variance.
            (string Name, Func<float[]> Make, float Volume, float Variance)[] sounds =
            {
                ("Pop", Pop, 0.7f, 0.08f),
                ("Nope", Nope, 0.55f, 0.02f),
                ("Tick", Tick, 0.35f, 0.06f),
                ("Thud", Thud, 0.6f, 0.05f),
                ("Merge", Merge, 0.6f, 0f),
                ("Fanfare", Fanfare, 0.6f, 0f),
                ("LockClick", LockClick, 0.6f, 0.03f),
                ("Chime", Chime, 0.55f, 0.03f),
                ("CoinTick", CoinTick, 0.4f, 0.1f),
                ("PowerUp", PowerUp, 0.55f, 0f),
                ("Buzz", Buzz, 0.45f, 0f),
                ("Thump", Thump, 0.7f, 0.06f),
            };

            if (sounds.Length != Enum.GetValues(typeof(SoundCue)).Length)
            {
                throw new InvalidOperationException("Every SoundCue needs a sound here, in the enum's order.");
            }

            var bank = EditorAssets.GetOrCreateAsset<SoundBank>(BankPath);
            var serialized = new SerializedObject(bank);
            SerializedProperty array = serialized.FindProperty("_sounds");
            array.arraySize = sounds.Length;
            for (int cue = 0; cue < sounds.Length; cue++)
            {
                SerializedProperty sound = array.GetArrayElementAtIndex(cue);
                sound.FindPropertyRelative("_clip").objectReferenceValue = Save(sounds[cue].Name, sounds[cue].Make());
                sound.FindPropertyRelative("_volume").floatValue = sounds[cue].Volume;
                sound.FindPropertyRelative("_pitchVariance").floatValue = sounds[cue].Variance;
            }

            serialized.ApplyModifiedPropertiesWithoutUndo();
            return bank;
        }

        // A bubbly pop: a falling sine with a click at the start.
        private static float[] Pop() => Render(0.09f, t =>
            Sine(Sweep(t, 950f, 420f, 0.09f)) * Decay(t, 45f) * Attack(t, 0.003f) + Click(t, 0.004f) * 0.3f);

        // "Nope": two soft square blips, the second lower.
        private static float[] Nope() => Render(0.22f, t =>
            Square(t, 320f) * Blip(t, 0f, 0.09f) + Square(t, 230f) * Blip(t, 0.11f, 0.09f));

        private static float[] Tick() => Render(0.03f, t => Sine(Phase(t, 2200f)) * Decay(t, 150f));

        private static float[] Thud() => Render(0.14f, t =>
            (Sine(Sweep(t, 140f, 70f, 0.14f)) + Rumble() * 0.25f) * Decay(t, 30f) * Attack(t, 0.002f));

        // A bell: a fundamental with soft overtones; the combo raises its pitch at play time.
        private static float[] Merge() => Render(0.35f, t => Bell(t, 740f, 9f));

        // C, E, G, then a held high C.
        private static float[] Fanfare() => Render(0.65f, t =>
        {
            float sum = 0f;
            for (int note = 0; note < FanfareNotes.Length; note++)
            {
                float start = note * 0.09f;
                float length = note == FanfareNotes.Length - 1 ? 0.38f : 0.12f;
                sum += Triangle(t, FanfareNotes[note]) * Blip(t, start, length);
            }

            return sum;
        });

        private static float[] LockClick() => Render(0.1f, t =>
            (Rumble() * 0.5f + Sine(Phase(t, 3000f))) * (Blip(t, 0f, 0.008f) + Blip(t, 0.06f, 0.01f)));

        // Two bell notes, a fifth apart.
        private static float[] Chime() => Render(0.5f, t => Bell(t, 1318.5f, 7f) + (t >= 0.1f ? Bell(t - 0.1f, 1975.5f, 7f) : 0f));

        private static float[] CoinTick() => Render(0.08f, t =>
            (Sine(Phase(t, 2600f)) + Sine(Phase(t, 3900f)) * 0.6f) * Decay(t, 50f) * Attack(t, 0.001f));

        // A rising sweep with a little vibrato.
        private static float[] PowerUp() => Render(0.38f, t =>
        {
            float vibrato = 1f + 0.02f * Mathf.Sin(2f * Mathf.PI * 12f * t);
            return Sine(Sweep(t, 330f, 1320f, 0.38f) * vibrato) * Attack(t, 0.02f) * Release(t, 0.38f, 0.08f);
        });

        private static float[] Buzz() => Render(0.22f, t =>
            Saw(t, 140f) * (0.75f + 0.25f * Mathf.Sin(2f * Mathf.PI * 30f * t)) * Attack(t, 0.005f) * Release(t, 0.22f, 0.05f));

        private static float[] Thump() => Render(0.16f, t =>
            (Sine(Sweep(t, 95f, 55f, 0.16f)) + Rumble() * 0.2f) * Decay(t, 22f) * Attack(t, 0.002f));

        private static float Bell(float t, float frequency, float decay) =>
            (Sine(Phase(t, frequency)) + 0.5f * Sine(Phase(t, frequency * 2f)) + 0.25f * Sine(Phase(t, frequency * 3.01f))) *
            Decay(t, decay) * Attack(t, 0.003f);

        private static float Phase(float t, float frequency) => 2f * Mathf.PI * frequency * t;

        // An exponential glide between two frequencies, as a phase.
        private static float Sweep(float t, float from, float to, float duration)
        {
            float k = Mathf.Log(to / from) / duration;
            return 2f * Mathf.PI * from * (Mathf.Exp(k * t) - 1f) / k;
        }

        private static float Sine(float phase) => Mathf.Sin(phase);

        // A few odd harmonics: square-like, but soft.
        private static float Square(float t, float frequency) =>
            Sine(Phase(t, frequency)) + Sine(Phase(t, frequency * 3f)) / 3f + Sine(Phase(t, frequency * 5f)) / 5f;

        private static float Triangle(float t, float frequency) =>
            Sine(Phase(t, frequency)) - Sine(Phase(t, frequency * 3f)) / 9f + Sine(Phase(t, frequency * 5f)) / 25f;

        private static float Saw(float t, float frequency)
        {
            float sum = 0f;
            for (int harmonic = 1; harmonic <= 6; harmonic++)
            {
                sum += Sine(Phase(t, frequency * harmonic)) / harmonic;
            }

            return sum;
        }

        private static float Rumble() => (float)Noise.NextDouble() * 2f - 1f;

        private static float Click(float t, float length) => t < length ? Rumble() * (1f - t / length) : 0f;

        private static float Decay(float t, float rate) => Mathf.Exp(-rate * t);

        private static float Attack(float t, float length) => t < length ? t / length : 1f;

        private static float Release(float t, float duration, float length) => t > duration - length ? (duration - t) / length : 1f;

        // A short note: quick attack, steady, quick release.
        private static float Blip(float t, float start, float length)
        {
            float local = t - start;
            if (local < 0f || local > length)
            {
                return 0f;
            }

            return Attack(local, 0.004f) * Release(local, length, Mathf.Min(0.04f, length * 0.5f)) * Decay(local, 6f);
        }

        private static float[] Render(float seconds, Func<float, float> wave)
        {
            var samples = new float[Mathf.CeilToInt(seconds * Rate)];
            float peak = 0f;
            for (int index = 0; index < samples.Length; index++)
            {
                samples[index] = wave(index / (float)Rate);
                peak = Mathf.Max(peak, Mathf.Abs(samples[index]));
            }

            float gain = peak > 0f ? Peak / peak : 1f;
            for (int index = 0; index < samples.Length; index++)
            {
                samples[index] *= gain;
            }

            return samples;
        }

        private static AudioClip Save(string name, float[] samples)
        {
            EditorAssets.EnsureFolder(Folder);
            string path = $"{Folder}/{name}.wav";
            File.WriteAllBytes(path, Wav(samples));
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);

            // Short clips: decoded once on load, so a play costs no decoding.
            var importer = (AudioImporter)AssetImporter.GetAtPath(path);
            importer.forceToMono = true;
            AudioImporterSampleSettings settings = importer.defaultSampleSettings;
            settings.loadType = AudioClipLoadType.DecompressOnLoad;
            settings.compressionFormat = AudioCompressionFormat.ADPCM;
            importer.defaultSampleSettings = settings;
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<AudioClip>(path);
        }

        // 16-bit mono PCM.
        private static byte[] Wav(float[] samples)
        {
            using (var stream = new MemoryStream())
            using (var writer = new BinaryWriter(stream))
            {
                int dataBytes = samples.Length * 2;
                writer.Write(new[] { (byte)'R', (byte)'I', (byte)'F', (byte)'F' });
                writer.Write(36 + dataBytes);
                writer.Write(new[] { (byte)'W', (byte)'A', (byte)'V', (byte)'E', (byte)'f', (byte)'m', (byte)'t', (byte)' ' });
                writer.Write(16);
                writer.Write((short)1);
                writer.Write((short)1);
                writer.Write(Rate);
                writer.Write(Rate * 2);
                writer.Write((short)2);
                writer.Write((short)16);
                writer.Write(new[] { (byte)'d', (byte)'a', (byte)'t', (byte)'a' });
                writer.Write(dataBytes);
                foreach (float sample in samples)
                {
                    writer.Write((short)(Mathf.Clamp(sample, -1f, 1f) * short.MaxValue));
                }

                return stream.ToArray();
            }
        }
    }
}
