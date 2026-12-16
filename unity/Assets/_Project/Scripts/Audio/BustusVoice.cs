using UnityEngine;

namespace BustWars.Game.Audio
{
    /// <summary>
    /// M6: Bustus' voice, generated in code (GDD section 11.1: he talks in pompous gibberish, no real words).
    /// A buzzing throat goes through two resonances, which is what makes the ear hear vowels.
    /// </summary>
    public static class BustusVoice
    {
        private const int Rate = 44100;

        // One syllable: pitch and vowel glide from one value to the other.
        private readonly struct Syllable
        {
            public readonly float Sec, FromHz, ToHz, Volume, Breath;
            public readonly char From, To;

            public Syllable(float sec, float fromHz, float toHz, char from, char to, float volume = 1f, float breath = 0.05f)
            {
                Sec = sec; FromHz = fromHz; ToHz = toHz; From = from; To = to; Volume = volume; Breath = breath;
            }
        }

        /// <summary>The voice for one of the Bust... sounds; null for any other sound.</summary>
        public static float[] Build(Sfx sfx)
        {
            switch (sfx)
            {
                case Sfx.BustHmpf: return Say(0f, S(0.12f, 150f, 175f, 'm', 'm', 0.6f), S(0.3f, 170f, 105f, 'e', 'm', 1f, 0.2f));
                case Sfx.BustGrunt: return Say(0f, S(0.22f, 165f, 100f, 'u', 'a', 1f, 0.2f));
                case Sfx.BustMumble:
                    return Say(0f, S(0.14f, 130f, 145f, 'm', 'o'), S(0.1f, 150f, 135f, 'e', 'u'), S(0.16f, 125f, 150f, 'o', 'm'),
                        S(0.12f, 155f, 140f, 'a', 'e'), S(0.22f, 135f, 110f, 'u', 'm'));
                case Sfx.BustMoan: return Say(0.03f, S(0.25f, 190f, 260f, 'o', 'o'), S(0.6f, 260f, 170f, 'o', 'u'));
                case Sfx.BustAlarm:
                    return Say(0.02f, S(0.28f, 330f, 420f, 'a', 'a'), S(0.28f, 420f, 340f, 'i', 'a'), S(0.28f, 340f, 440f, 'a', 'a'),
                        S(0.45f, 440f, 320f, 'i', 'a'));
                case Sfx.BustScream: return Say(0.05f, S(0.3f, 300f, 520f, 'a', 'a'), S(1.7f, 520f, 170f, 'a', 'o'));
                case Sfx.BustSigh: return Say(0f, S(0.25f, 150f, 190f, 'a', 'a', 0.6f, 0.5f), S(0.7f, 185f, 95f, 'a', 'u', 0.7f, 0.5f));
                case Sfx.BustYawn:
                    return Say(0.01f, S(0.5f, 130f, 200f, 'm', 'a', 0.6f, 0.45f), S(0.9f, 205f, 150f, 'a', 'a', 0.8f, 0.3f), S(0.7f, 150f, 85f, 'o', 'm', 0.5f, 0.45f));
                case Sfx.BustLaugh:
                    return Say(0.02f, S(0.13f, 260f, 240f, 'e', 'e', 0.9f, 0.2f), S(0.13f, 285f, 250f, 'e', 'e', 0.9f, 0.2f),
                        S(0.13f, 255f, 225f, 'e', 'e', 0.8f, 0.2f), S(0.13f, 240f, 210f, 'e', 'a', 0.7f, 0.2f), S(0.3f, 215f, 140f, 'e', 'u', 0.6f, 0.3f));
                case Sfx.BustSnicker:
                    return Say(0f, S(0.15f, 120f, 110f, 'o', 'o'), S(0.15f, 128f, 112f, 'o', 'o'), S(0.15f, 135f, 115f, 'o', 'o'),
                        S(0.15f, 125f, 108f, 'o', 'o'), S(0.45f, 140f, 90f, 'a', 'o'));
                default: return null;
            }
        }

        private static Syllable S(float sec, float fromHz, float toHz, char from, char to, float volume = 1f, float breath = 0.05f)
            => new Syllable(sec, fromHz, toHz, from, to, volume, breath);

        // First two resonances of a vowel, in Hz; 'm' is a closed mouth.
        private static Vector2 Vowel(char v)
        {
            switch (v)
            {
                case 'a': return new Vector2(720f, 1200f);
                case 'e': return new Vector2(480f, 1750f);
                case 'i': return new Vector2(300f, 2200f);
                case 'o': return new Vector2(450f, 850f);
                case 'u': return new Vector2(320f, 750f);
                default: return new Vector2(250f, 900f);
            }
        }

        private static float[] Say(float vibrato, params Syllable[] syllables)
        {
            int total = 0;
            foreach (Syllable s in syllables) total += Mathf.CeilToInt(s.Sec * Rate);
            var data = new float[total];
            var rng = new System.Random(total);
            float phase = 0f, low1 = 0f, band1 = 0f, low2 = 0f, band2 = 0f, peak = 1e-4f;
            int at = 0;
            foreach (Syllable s in syllables)
            {
                int n = Mathf.CeilToInt(s.Sec * Rate);
                for (int i = 0; i < n; i++, at++)
                {
                    float t = (float)i / n;
                    float hz = Mathf.Lerp(s.FromHz, s.ToHz, t) * (1f + vibrato * Mathf.Sin(2f * Mathf.PI * 7f * at / Rate));
                    phase = Mathf.Repeat(phase + hz / Rate, 1f);
                    float hiss = (float)(rng.NextDouble() * 2.0 - 1.0);
                    float throat = Mathf.Lerp(1f - 2f * phase, hiss, s.Breath);
                    Vector2 f = Vector2.Lerp(Vowel(s.From), Vowel(s.To), t);
                    // Two state-variable band-pass filters, one per resonance.
                    float voice = Resonate(throat, f.x, ref low1, ref band1) + 0.6f * Resonate(throat, f.y, ref low2, ref band2);
                    float env = Mathf.Min(1f, t * s.Sec / 0.025f) * Mathf.Min(1f, (1f - t) * s.Sec / 0.05f);
                    data[at] = voice * env * s.Volume;
                    peak = Mathf.Max(peak, Mathf.Abs(data[at]));
                }
            }
            for (int i = 0; i < data.Length; i++) data[i] *= 0.75f / peak;
            return data;
        }

        private static float Resonate(float input, float hz, ref float low, ref float band)
        {
            const float damping = 0.18f;
            float k = 2f * Mathf.Sin(Mathf.PI * hz / Rate);
            low += k * band;
            float high = input - low - damping * band;
            band += k * high;
            return band;
        }
    }
}
