using UnityEngine;

namespace BustWars.Game.Audio
{
    /// <summary>Every sound effect of the game (docs/AUDIO_VFX.md).</summary>
    public enum Sfx
    {
        Pop,          // pick up, respawn arrival
        Plop,         // drop
        Denied,       // inventory full
        Whoosh,       // throw (volume grows with the charge)
        KnockWood,    // crate / plank impact
        KnockStone,   // brick impact
        Paf,          // bare hand hit
        Swing,        // bare hand miss
        Bonk,         // bust hit
        Scream,       // ragdoll
        Crash,        // bust falls
        Jingle,       // victory
        Step,
        Hop,          // jump
        Thud,         // landing
        Hurt,         // the local player takes damage
        HitPlayer,    // a hit lands on another player (heard by everyone)
        KnockOut,     // a player dies from hits
        Revive,       // back in the game after the respawn delay
        PickaxeHit,   // metallic clink
        BatHit,       // wooden tock
        MalletHit,    // big heavy bong
        BowDraw,      // creak when drawing
        BowShot,      // twang
        ArrowThunk,   // arrow lands in wood or stone
        Coin,         // gold picked up
        Purchase,     // till of the shop
        ShopOpen,     // counter opens
        ShopClose,    // counter closes
        UiHover,      // the mouse enters a button
        UiClick,      // a button is pressed
        Boom,         // bomb explosion
        Fuse,         // lit bomb tick
        Swap,         // swap ball: two players trade places
        Strike,       // bowling ball hits
        Roll,         // bowling ball leaves the hand
        MagnetHum,    // magnet on (looped)
        PlaceWood,    // a wooden piece lands
        PlaceStone,   // a stone piece lands
        Rotate,       // R turns the preview
        Crack,        // a piece is hit
        Spring,       // a trampoline throws someone
        NetSave,      // a safety net catches its bust
        Slip,         // an enemy starts sliding on a slippery floor
        DoorRoll,     // a team door opens for a teammate
        BreakWood,    // a wooden piece breaks
        BreakStone,   // a stone piece breaks
        CountTick,    // 3-2-1 before the barrier drops
        Gong,         // the preparation ends
        Horn,         // the tension phase starts
        Alarm,        // sudden death starts
        BustHmpf,     // Bustus: an opponent comes close
        BustGrunt,    // Bustus: he is hit
        BustMumble,   // Bustus: worried
        BustMoan,     // Bustus: panicked
        BustAlarm,    // Bustus: terrified: about to fall
        BustScream,   // Bustus: he falls
        BustSigh,     // Bustus: a teammate straightened him
        BustLaugh,    // Bustus: nervous laugh after the safety net
        BustYawn,     // Bustus: nobody attacks him, how dull
        BustSnicker,  // Bustus: the winner's sneer (keep last: AudioLevels)
        Thunder,      // after a bolt of lightning
        BirdChirp,    // a bird on its column
        BirdCry,      // a flock passes high above
        WingFlap,     // a bird flies away
        TorchLight,   // a torch catches fire
    }

    /// <summary>
    /// Builds the clips of <see cref="Sfx"/>. M6: recorded sounds in Resources/Sfx/&lt;name&gt;/ (Kenney packs, CC0,
    /// see Audio/LICENSE_Kenney.txt) win, with a random variant each time; the others stay generated in code.
    /// Keep one instance and destroy it with its owner.
    /// </summary>
    public sealed class SfxBank
    {
        private const int Rate = 44100;
        private readonly AudioClip[][] _clips;
        private readonly int[] _last;
        private readonly bool[] _generated;

        public SfxBank()
        {
            var values = (Sfx[])System.Enum.GetValues(typeof(Sfx));
            _clips = new AudioClip[values.Length][];
            _last = new int[values.Length];
            _generated = new bool[values.Length];
            foreach (Sfx s in values)
            {
                AudioClip[] recorded = Resources.LoadAll<AudioClip>("Sfx/" + s);
                foreach (AudioClip c in recorded) c.LoadAudioData(); // no delay on the first hit
                _generated[(int)s] = recorded.Length == 0;
                _clips[(int)s] = recorded.Length > 0 ? recorded : new[] { Build(s) };
            }
        }

        /// <summary>One variant of the sound, never the same one twice in a row.</summary>
        public AudioClip this[Sfx s]
        {
            get
            {
                AudioClip[] v = _clips[(int)s];
                if (v.Length == 1) return v[0];
                int i = Random.Range(0, v.Length - 1);
                if (i >= _last[(int)s]) i++;
                _last[(int)s] = i;
                return v[i];
            }
        }

        public void Destroy()
        {
            // Only the generated clips: loaded ones are assets.
            for (int i = 0; i < _clips.Length; i++)
                if (_generated[i]) Object.Destroy(_clips[i][0]);
        }

        private static AudioClip Build(Sfx s)
        {
            float[] voice = BustusVoice.Build(s);
            if (voice != null) return Make(s.ToString(), voice);
            switch (s)
            {
                case Sfx.Pop: return ProceduralSfx.Pop();
                case Sfx.Plop: return Tone("Plop", 0.1f, 300f, 120f, 0.1f, 0.5f);
                case Sfx.PlaceWood: return Tone("PlaceWood", 0.16f, 180f, 110f, 0.55f, 0.8f);
                case Sfx.PlaceStone: return Tone("PlaceStone", 0.22f, 120f, 70f, 0.7f, 0.9f);
                case Sfx.Crack: return Noise("Crack", 0.12f, 0.6f, 0.7f, attack: 0.002f);
                case Sfx.BreakWood: return Noise("BreakWood", 0.5f, 0.7f, 0.9f, attack: 0.005f);
                case Sfx.BreakStone: return Noise("BreakStone", 0.7f, 0.85f, 1f, attack: 0.005f);
                case Sfx.NetSave: return Tone("NetSave", 0.6f, 110f, 70f, 0.25f, 0.9f);
                case Sfx.Spring: return Tone("Spring", 0.4f, 160f, 620f, 0.05f, 0.8f);
                case Sfx.Slip: return Tone("Slip", 0.3f, 900f, 450f, 0.5f, 0.35f);
                case Sfx.DoorRoll: return Tone("DoorRoll", 0.25f, 260f, 180f, 0.45f, 0.35f);
                case Sfx.Rotate: return Tone("Rotate", 0.05f, 700f, 900f, 0.1f, 0.3f);
                case Sfx.Denied: return Tone("Denied", 0.18f, 180f, 160f, 0f, 0.35f, square: true);
                case Sfx.Whoosh: return Noise("Whoosh", 0.3f, 0.12f, 0.6f, attack: 0.4f);
                case Sfx.KnockWood: return Tone("KnockWood", 0.12f, 220f, 140f, 0.6f, 0.7f);
                case Sfx.KnockStone: return Tone("KnockStone", 0.1f, 900f, 500f, 0.8f, 0.5f);
                case Sfx.Paf: return Tone("Paf", 0.09f, 400f, 150f, 0.9f, 0.8f);
                case Sfx.Swing: return Noise("Swing", 0.15f, 0.2f, 0.25f, attack: 0.5f);
                case Sfx.Bonk: return Tone("Bonk", 0.3f, 700f, 330f, 0.15f, 0.7f);
                case Sfx.Scream: return Wobble("Scream", 0.8f, 900f, 450f, 0.35f);
                case Sfx.Crash: return Noise("Crash", 1.2f, 0.5f, 0.9f, attack: 0.01f);
                case Sfx.Jingle: return Arpeggio("Jingle", new[] { 523f, 659f, 784f, 1047f }, 0.14f);
                case Sfx.Step: return Noise("Step", 0.06f, 0.15f, 0.25f, attack: 0.05f);
                case Sfx.Hop: return Tone("Hop", 0.08f, 250f, 420f, 0.2f, 0.25f);
                case Sfx.Thud: return Tone("Thud", 0.12f, 120f, 60f, 0.5f, 0.6f);
                case Sfx.Hurt: return Tone("Hurt", 0.16f, 260f, 110f, 0.35f, 0.75f);
                case Sfx.HitPlayer: return Tone("HitPlayer", 0.11f, 520f, 180f, 0.7f, 0.85f);
                case Sfx.KnockOut: return Wobble("KnockOut", 0.6f, 500f, 160f, 0.4f);
                case Sfx.Revive: return Arpeggio("Revive", new[] { 392f, 523f, 659f }, 0.09f);
                case Sfx.PickaxeHit: return Tone("PickaxeHit", 0.14f, 1800f, 1500f, 0.35f, 0.55f);
                case Sfx.BatHit: return Tone("BatHit", 0.12f, 520f, 300f, 0.45f, 0.85f);
                case Sfx.MalletHit: return Tone("MalletHit", 0.45f, 180f, 70f, 0.4f, 1f);
                case Sfx.BowDraw: return Noise("BowDraw", 0.35f, 0.7f, 0.25f, attack: 0.8f);
                case Sfx.BowShot: return Tone("BowShot", 0.2f, 140f, 110f, 0.1f, 0.7f);
                case Sfx.Coin: return Arpeggio("Coin", new[] { 1319f, 1760f }, 0.05f);
                case Sfx.Purchase: return Arpeggio("Purchase", new[] { 880f, 1109f, 1319f, 1760f }, 0.06f);
                case Sfx.UiHover: return Tone("UiHover", 0.035f, 950f, 1050f, 0f, 0.25f);
                case Sfx.UiClick: return Tone("UiClick", 0.06f, 520f, 380f, 0.12f, 0.45f);
                case Sfx.ShopOpen: return Tone("ShopOpen", 0.12f, 500f, 800f, 0.05f, 0.4f);
                case Sfx.ShopClose: return Tone("ShopClose", 0.12f, 800f, 500f, 0.05f, 0.4f);
                case Sfx.Boom: return Noise("Boom", 0.9f, 0.9f, 1f, attack: 0.01f);
                case Sfx.Fuse: return Tone("Fuse", 0.05f, 2400f, 2200f, 0.2f, 0.35f, square: true);
                case Sfx.Swap: return Tone("Swap", 0.3f, 300f, 1400f, 0.1f, 0.6f);
                case Sfx.Strike: return Tone("Strike", 0.25f, 220f, 120f, 0.5f, 0.9f);
                case Sfx.Roll: return Noise("Roll", 0.5f, 0.85f, 0.5f, attack: 0.3f);
                case Sfx.MagnetHum: return Tone("MagnetHum", 1f, 110f, 110f, 0.05f, 0.4f, square: true);
                case Sfx.CountTick: return Tone("CountTick", 0.09f, 1250f, 1200f, 0.05f, 0.5f);
                case Sfx.Gong: return Tone("Gong", 2f, 150f, 140f, 0.15f, 1f);
                case Sfx.Horn: return Tone("Horn", 0.9f, 220f, 330f, 0.05f, 0.7f, square: true);
                case Sfx.Alarm: return Wobble("Alarm", 1.4f, 900f, 650f, 0.6f);
                case Sfx.ArrowThunk: return Tone("ArrowThunk", 0.1f, 300f, 160f, 0.6f, 0.6f);
                case Sfx.Thunder: return Thunder();
                case Sfx.BirdChirp: return Calls("BirdChirp", 3, 0.11f, 0.05f, 2900f, 4300f, 0.35f);
                case Sfx.BirdCry: return Calls("BirdCry", 3, 0.26f, 0.12f, 1650f, 1050f, 0.5f);
                case Sfx.WingFlap: return Wings();
                case Sfx.TorchLight: return Noise("TorchLight", 0.45f, 0.75f, 0.9f, attack: 0.3f);
                default: return Tone(s.ToString(), 0.1f, 440f, 440f, 0f, 0.3f);
            }
        }

        // Pitch sweep with an optional noise share (0..1) and a fast decay.
        private static AudioClip Tone(string name, float sec, float fromHz, float toHz, float noise, float volume, bool square = false)
        {
            int n = Mathf.CeilToInt(sec * Rate);
            var d = new float[n];
            var rng = new System.Random(name.Length * 31 + n);
            double phase = 0;
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / n;
                phase += 2.0 * System.Math.PI * Mathf.Lerp(fromHz, toHz, t) / Rate;
                float tone = (float)System.Math.Sin(phase);
                if (square) tone = tone >= 0f ? 0.6f : -0.6f;
                float hiss = (float)(rng.NextDouble() * 2.0 - 1.0);
                float env = Mathf.Min(1f, t * 80f) * (1f - t) * (1f - t);
                d[i] = (tone * (1f - noise) + hiss * noise) * env * volume;
            }
            return Make(name, d);
        }

        // Low-passed noise burst: whooshes, steps, crashes. Smoothness 0..1 (higher = darker).
        private static AudioClip Noise(string name, float sec, float smoothness, float volume, float attack)
        {
            int n = Mathf.CeilToInt(sec * Rate);
            var d = new float[n];
            var rng = new System.Random(name.Length * 17 + n);
            float low = 0f;
            float k = Mathf.Lerp(0.6f, 0.02f, smoothness);
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / n;
                low += ((float)(rng.NextDouble() * 2.0 - 1.0) - low) * k;
                float env = (attack > 0f ? Mathf.Min(1f, t / attack) : 1f) * (1f - t);
                d[i] = low * env * volume * 2f;
            }
            return Make(name, d);
        }

        // A crack, then a long rumble rolling away in waves.
        private static AudioClip Thunder()
        {
            int n = Rate * 4;
            var d = new float[n];
            var rng = new System.Random(41);
            float low = 0f, lower = 0f, peak = 1e-4f;
            for (int i = 0; i < n; i++)
            {
                float sec = (float)i / Rate;
                float hiss = (float)(rng.NextDouble() * 2.0 - 1.0);
                low += (hiss - low) * 0.05f;
                lower += (low - lower) * 0.03f;
                float roll = (0.55f + 0.45f * Mathf.Sin(sec * 7.3f) * Mathf.Sin(sec * 2.9f + 1f)) * Mathf.Exp(-sec * 0.9f) * Mathf.Min(1f, sec * 12f) * Mathf.Clamp01((4f - sec) * 2f);
                d[i] = lower * roll * 6f + low * Mathf.Exp(-sec * 9f) * Mathf.Min(1f, sec * 200f) * 1.2f;
                peak = Mathf.Max(peak, Mathf.Abs(d[i]));
            }
            for (int i = 0; i < n; i++) d[i] *= 0.95f / peak;
            return Make("Thunder", d);
        }

        // Short whistles one after the other, each a little lower: birds.
        private static AudioClip Calls(string name, int count, float callSec, float gapSec, float fromHz, float toHz, float volume)
        {
            int call = Mathf.CeilToInt(callSec * Rate), every = call + Mathf.CeilToInt(gapSec * Rate);
            var d = new float[every * count];
            double phase = 0;
            for (int c = 0; c < count; c++)
                for (int i = 0; i < call; i++)
                {
                    float t = (float)i / call;
                    float hz = Mathf.Lerp(fromHz, toHz, t) * (1f - 0.07f * c) * (1f + 0.03f * Mathf.Sin(t * 50f));
                    phase += 2.0 * System.Math.PI * hz / Rate;
                    d[c * every + i] = (float)(System.Math.Sin(phase) + 0.25 * System.Math.Sin(phase * 2.0)) * Mathf.Sin(t * Mathf.PI) * volume * (1f - 0.2f * c);
                }
            return Make(name, d);
        }

        // Soft quick beats, fading as the bird leaves.
        private static AudioClip Wings()
        {
            int n = Mathf.CeilToInt(0.9f * Rate);
            var d = new float[n];
            var rng = new System.Random(5);
            float low = 0f;
            for (int i = 0; i < n; i++)
            {
                float sec = (float)i / Rate;
                low += ((float)(rng.NextDouble() * 2.0 - 1.0) - low) * 0.12f;
                float beat = Mathf.Max(0f, Mathf.Sin(sec * Mathf.PI * 2f * 10f));
                d[i] = low * beat * beat * (1f - sec / 0.9f) * 2.2f;
            }
            return Make("WingFlap", d);
        }

        // Cartoon voice: vibrato on a falling pitch.
        private static AudioClip Wobble(string name, float sec, float fromHz, float toHz, float volume)
        {
            int n = Mathf.CeilToInt(sec * Rate);
            var d = new float[n];
            double phase = 0;
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / n;
                float hz = Mathf.Lerp(fromHz, toHz, t) * (1f + 0.06f * Mathf.Sin(t * 70f));
                phase += 2.0 * System.Math.PI * hz / Rate;
                float s = (float)(System.Math.Sin(phase) + 0.4 * System.Math.Sin(phase * 2.0) + 0.2 * System.Math.Sin(phase * 3.0));
                float env = Mathf.Min(1f, t * 20f) * (1f - t * t);
                d[i] = s * env * volume * 0.6f;
            }
            return Make(name, d);
        }

        private static AudioClip Arpeggio(string name, float[] notesHz, float noteSec)
        {
            int per = Mathf.CeilToInt(noteSec * Rate);
            var d = new float[per * notesHz.Length + per * 2];
            for (int k = 0; k < notesHz.Length; k++)
            {
                bool last = k == notesHz.Length - 1;
                int len = last ? per * 3 : per;
                for (int i = 0; i < len; i++)
                {
                    float t = (float)i / len;
                    float env = Mathf.Min(1f, t * 40f) * (1f - t);
                    d[k * per + i] += (float)System.Math.Sin(2.0 * System.Math.PI * notesHz[k] * i / Rate) * env * 0.35f;
                }
            }
            return Make(name, d);
        }

        private static AudioClip Make(string name, float[] data)
        {
            var clip = AudioClip.Create(name, data.Length, 1, Rate, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
