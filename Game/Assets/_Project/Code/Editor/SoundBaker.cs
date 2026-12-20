using System;
using System.IO;
using UnityEditor;
using UnityEngine;
using Random = System.Random;

namespace Game.Editor
{
    /// <summary>Makes every sound effect from a few formulas, so that they all come from the same world: wood, stone and soft bells.</summary>
    public static class SoundBaker
    {
        private const string k_Folder = "Assets/_Project/Audio/Effects";
        private const int k_Rate = 44100;
        private const float k_Peak = 0.8f;

        private const float k_D = 293.66f; // the music for world 2 is in D as well

        [MenuItem("Tools/Bake Sounds")]
        public static void Bake()
        {
            Directory.CreateDirectory(k_Folder);
            for (int i = 0; i < 3; i++)
                Write(k_Folder, $"Turn{i + 1}", Turn(i), 0.5f);
            Write(k_Folder, "Locked", Locked(), 0.6f);
            Write(k_Folder, "Win", Win(), 0.85f);
            Write(k_Folder, "Click", Click(), 0.45f);
            AssetDatabase.Refresh();
        }

        // A stone turns in its socket: a short scrape that ends in a soft knock.
        private static float[] Turn(int variant)
        {
            var sound = new float[(int)(0.2f * k_Rate)];
            AddNoise(sound, 0, 0.07f, 900 + 130 * variant, 0.35f, 10 + variant);
            AddTone(sound, 0.055f, 172 - 9 * variant, 0.8f, 0.035f);
            AddTone(sound, 0.055f, 341 + 21 * variant, 0.25f, 0.018f);
            AddNoise(sound, 0.055f, 0.02f, 1700, 0.3f, 20 + variant);
            return sound;
        }

        private static float[] Locked()
        {
            var sound = new float[(int)(0.28f * k_Rate)];
            foreach (float start in new[] { 0f, 0.085f })
            {
                AddTone(sound, start, 118, 0.9f, 0.045f);
                AddTone(sound, start, 203, 0.3f, 0.025f);
                AddNoise(sound, start, 0.02f, 700, 0.35f, 31);
            }
            return sound;
        }

        // Magic that settles: a run of bells, a warm chord without an edge, and sparks that fall after it.
        private static float[] Win()
        {
            var sound = new float[(int)(3.4f * k_Rate)];
            int[] scale = { 0, 2, 4, 7, 9 };
            float Step(int i) => k_D * Mathf.Pow(2, (scale[i % 5] + 12 * (i / 5)) / 12f);
            const float chordAt = 0.5f;
            for (int i = 0; i < 11; i++) // slower and slower
                AddPluck(sound, chordAt * Mathf.Pow(i / 11f, 1.3f), Step(i), 0.18f + 0.02f * i);
            foreach (float part in new[] { 2f, 3, 4, 5 })
                AddPluck(sound, chordAt, k_D * part, 0.4f);
            float[] voices = { 0.5f, 0.75f, 1, 1.25f, 1.5f, 2 };
            for (int i = 0; i < sound.Length; i++)
            {
                float t = (float)i / k_Rate;
                float swell = Mathf.SmoothStep(0, 1, t / (chordAt + 0.35f)) * Mathf.Exp(-Mathf.Max(0, t - chordAt - 0.5f) / 0.75f);
                for (int v = 0; v < voices.Length; v++)
                {
                    float tremble = 0.16f * Mathf.Sin(2 * Mathf.PI * (4.6f + 0.3f * v) * t); // like a choir, never quite still
                    float phase = 2 * Mathf.PI * k_D * voices[v] * t;
                    sound[i] += 0.085f / (1 + 0.3f * v) * swell * (Mathf.Sin(phase + tremble) + 0.5f * Mathf.Sin(phase * 1.003f));
                }
            }
            var random = new Random(4);
            for (int i = 0; i < 8; i++)
                AddTone(sound, chordAt + 0.2f + 0.14f * i + 0.06f * (float)random.NextDouble(), 2 * Step(14 - Mathf.Min(i, 9) + random.Next(0, 3)), 0.11f * Mathf.Exp(-i / 6f), 0.14f);
            return AddRoom(sound, 0.5f);
        }

        private static float[] Click()
        {
            var sound = new float[(int)(0.09f * k_Rate)];
            AddTone(sound, 0, 620, 0.6f, 0.014f);
            AddTone(sound, 0, 1240, 0.2f, 0.008f);
            AddNoise(sound, 0, 0.008f, 2600, 0.25f, 3);
            return sound;
        }

        /// <summary>A thumb piano: a few partials, of which the high ones die quickly.</summary>
        internal static void AddPluck(float[] sound, float start, float frequency, float volume)
        {
            AddTone(sound, start, frequency, volume, 0.5f);
            AddTone(sound, start, frequency * 2.003f, volume * 0.22f, 0.22f);
            AddTone(sound, start, frequency * 3.01f, volume * 0.1f, 0.12f);
            AddTone(sound, start, frequency * 5.42f, volume * 0.1f, 0.03f);
        }

        internal static void AddTone(float[] sound, float start, float frequency, float volume, float decay)
        {
            int from = (int)(start * k_Rate);
            for (int i = from; i < sound.Length; i++)
            {
                float t = (float)(i - from) / k_Rate;
                float attack = Mathf.Clamp01(t / 0.003f); // without it, every tone starts with a crack
                sound[i] += volume * attack * Mathf.Exp(-t / decay) * Mathf.Sin(2 * Mathf.PI * frequency * t);
            }
        }

        private static void AddNoise(float[] sound, float start, float length, float frequency, float volume, int seed)
        {
            var random = new Random(seed);
            float low = 0;
            float band = 0;
            int from = (int)(start * k_Rate);
            int count = (int)(length * k_Rate);
            for (int i = 0; i < count && from + i < sound.Length; i++)
            {
                Filter(random, frequency, 0.5f, ref low, ref band);
                sound[from + i] += volume * Mathf.Sin(Mathf.PI * i / count) * band;
            }
        }

        // Noise around one frequency
        private static void Filter(Random random, float frequency, float damping, ref float low, ref float band)
        {
            float step = 2 * Mathf.Sin(Mathf.PI * frequency / k_Rate);
            low += step * band;
            band += step * ((float)random.NextDouble() * 2 - 1 - low - damping * band);
        }

        /// <summary>A small cave: echoes at uneven times, each softer and duller than the last.</summary>
        internal static float[] AddRoom(float[] dry, float amount)
        {
            var wet = new float[dry.Length];
            foreach (int delay in new[] { 1557, 1617, 1491, 1422, 1277, 1356 })
            {
                var line = new float[delay];
                float dull = 0;
                for (int i = 0; i < dry.Length; i++)
                {
                    float echo = line[i % delay];
                    dull = Mathf.Lerp(echo, dull, 0.35f);
                    line[i % delay] = dry[i] + 0.82f * dull;
                    wet[i] += echo / 6;
                }
            }
            for (int i = 0; i < dry.Length; i++)
            {
                float end = Mathf.Clamp01((dry.Length - i) / (0.15f * dry.Length)); // no cut at the end
                dry[i] = (dry[i] + amount * wet[i]) * end;
            }
            return dry;
        }

        /// <summary>As loud as possible times the volume, in 16 bits.</summary>
        internal static void Write(string folder, string name, float[] sound, float volume)
        {
            float peak = 0;
            foreach (float sample in sound)
                peak = Mathf.Max(peak, Mathf.Abs(sample));
            using var writer = new BinaryWriter(File.Create($"{folder}/{name}.wav"));
            int bytes = sound.Length * 2;
            writer.Write(new[] { 'R', 'I', 'F', 'F' });
            writer.Write(36 + bytes);
            writer.Write(new[] { 'W', 'A', 'V', 'E', 'f', 'm', 't', ' ' });
            writer.Write(16);
            writer.Write((short)1); // plain samples
            writer.Write((short)1); // one channel
            writer.Write(k_Rate);
            writer.Write(k_Rate * 2);
            writer.Write((short)2);
            writer.Write((short)16);
            writer.Write(new[] { 'd', 'a', 't', 'a' });
            writer.Write(bytes);
            foreach (float sample in sound)
                writer.Write((short)(sample / peak * volume * k_Peak * short.MaxValue));
        }
    }
}
