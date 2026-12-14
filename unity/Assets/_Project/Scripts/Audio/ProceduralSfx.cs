using UnityEngine;

namespace BustWars.Game.Audio
{
    /// <summary>
    /// Placeholder sounds generated in code (docs/QUALITY.md: no silent action, even before real assets).
    /// Each call builds a new clip: create them once (Awake) and keep them.
    /// </summary>
    public static class ProceduralSfx
    {
        private const int SampleRate = 44100;

        /// <summary>Descending whistle of a fall into the void (docs/AUDIO_VFX.md).</summary>
        public static AudioClip FallWhistle(float seconds = 0.9f, float startHz = 1400f, float endHz = 350f)
        {
            int n = Mathf.CeilToInt(seconds * SampleRate);
            var data = new float[n];
            double phase = 0;
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / n;
                float hz = Mathf.Lerp(startHz, endHz, t * t);
                phase += 2.0 * System.Math.PI * hz / SampleRate;
                float envelope = Mathf.Min(1f, t * 20f) * (1f - t);
                data[i] = (float)System.Math.Sin(phase) * envelope * 0.35f;
            }
            return Make("FallWhistle", data);
        }

        /// <summary>Short soft "pop" for an arrival (respawn).</summary>
        public static AudioClip Pop(float seconds = 0.12f)
        {
            int n = Mathf.CeilToInt(seconds * SampleRate);
            var data = new float[n];
            var noise = new System.Random(7); // fixed seed: the same placeholder every time
            double phase = 0;
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / n;
                float hz = Mathf.Lerp(520f, 180f, t);
                phase += 2.0 * System.Math.PI * hz / SampleRate;
                float decay = (1f - t) * (1f - t);
                float body = (float)System.Math.Sin(phase);
                float air = (float)(noise.NextDouble() * 2.0 - 1.0) * 0.25f;
                data[i] = (body + air) * decay * 0.5f;
            }
            return Make("Pop", data);
        }

        private static AudioClip Make(string name, float[] data)
        {
            var clip = AudioClip.Create(name, data.Length, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
