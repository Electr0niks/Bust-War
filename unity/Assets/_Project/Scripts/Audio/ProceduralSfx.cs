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

        /// <summary>Springy "boing" of a launch pad: a rising, wobbling tone.</summary>
        public static AudioClip Boing(float seconds = 0.45f)
        {
            int n = Mathf.CeilToInt(seconds * SampleRate);
            var data = new float[n];
            double phase = 0;
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / n;
                float wobble = 1f + 0.18f * Mathf.Sin(t * 38f) * (1f - t);
                float hz = Mathf.Lerp(140f, 520f, Mathf.Sqrt(t)) * wobble;
                phase += 2.0 * System.Math.PI * hz / SampleRate;
                float envelope = Mathf.Min(1f, t * 60f) * (1f - t) * (1f - t);
                data[i] = (float)System.Math.Sin(phase) * envelope * 0.45f;
            }
            return Make("Boing", data);
        }

        /// <summary>Seamless wind loop (filtered noise) for flights; play it looped and fade its volume.</summary>
        public static AudioClip WindLoop(float seconds = 2f)
        {
            int n = Mathf.CeilToInt(seconds * SampleRate);
            var data = new float[n];
            var noise = new System.Random(11);
            float low = 0f;
            for (int i = 0; i < n; i++)
            {
                low += ((float)(noise.NextDouble() * 2.0 - 1.0) - low) * 0.05f; // soft low-pass: "whoosh"
                float t = (float)i / n;
                float gust = 0.7f + 0.3f * Mathf.Sin(t * Mathf.PI * 2f * 2f); // two gusts per loop
                data[i] = low * gust * 1.6f;
            }
            // Cross-fade the ends so the loop has no click.
            int fade = SampleRate / 20;
            for (int i = 0; i < fade; i++)
            {
                float w = (float)i / fade;
                data[i] = data[i] * w + data[n - fade + i] * (1f - w);
            }
            System.Array.Resize(ref data, n - fade);
            return Make("WindLoop", data);
        }

        /// <summary>Seamless falling water: dark for rain, bright with little drips for a fountain. Brightness 0..1.</summary>
        public static AudioClip WaterLoop(float seconds, float brightness)
        {
            int n = Mathf.CeilToInt(seconds * SampleRate);
            var data = new float[n];
            var noise = new System.Random(23);
            float fast = 0f, slow = 0f, dripHz = 0f, dripAge = 1f;
            double phase = 0;
            float k = Mathf.Lerp(0.2f, 0.5f, brightness);
            for (int i = 0; i < n; i++)
            {
                float hiss = (float)(noise.NextDouble() * 2.0 - 1.0);
                fast += (hiss - fast) * k;
                slow += (fast - slow) * 0.06f;
                // A drip: a short rising note.
                if (noise.NextDouble() < brightness * 14.0 / SampleRate) { dripAge = 0f; dripHz = 700f + 900f * (float)noise.NextDouble(); }
                dripAge += 1f / SampleRate;
                phase += 2.0 * System.Math.PI * dripHz * (1f + dripAge * 5f) / SampleRate;
                float drip = (float)System.Math.Sin(phase) * Mathf.Exp(-dripAge * 45f) * 0.3f * brightness;
                data[i] = (fast - slow) * 0.55f + drip;
            }
            // Cross-fade the ends so the loop has no click.
            int fade = SampleRate / 10;
            for (int i = 0; i < fade; i++)
            {
                float w = (float)i / fade;
                data[i] = data[i] * w + data[n - fade + i] * (1f - w);
            }
            System.Array.Resize(ref data, n - fade);
            return Make("WaterLoop", data);
        }

        private static AudioClip Make(string name, float[] data)
        {
            var clip = AudioClip.Create(name, data.Length, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
