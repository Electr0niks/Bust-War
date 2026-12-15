using BustWars.Core.Match;
using BustWars.Game.Match;
using BustWars.Game.Network;
using BustWars.Game.Player;
using UnityEngine;

namespace BustWars.Game.Audio
{
    /// <summary>
    /// M6: the music (docs/AUDIO_VFX.md, rendered by tools/music.py). Menus and lobby have the full march. The
    /// match has three layers of the same length that always run together, so they stay in time: a light one,
    /// one more from the tension on, another in the sudden death. After the fall, a short winner's or loser's
    /// loop. Each machine decides alone, from what it already knows. One per scene (on the services object).
    /// </summary>
    public sealed class MusicPlayer : MonoBehaviour
    {
        private enum Mood { Silence, Menu, Match, Victory, Defeat }

        [SerializeField] private AudioClip menu;
        [Tooltip("Light, tension, sudden death: same length, stacked.")]
        [SerializeField] private AudioClip[] matchLayers;
        [SerializeField] private AudioClip victory;
        [SerializeField] private AudioClip defeat;
        [Tooltip("Level under the sound effects, before the player's own volume.")]
        [SerializeField, Range(0f, 1f)] private float gain = 0.6f;
        [SerializeField] private float moodFadeSec = 1.2f;
        [SerializeField] private float layerFadeSec = 4f;
        [Tooltip("Silence after the fall: the crash, the laugh and the replay come first.")]
        [SerializeField] private float afterFallSec = 5f;
        [Tooltip("A change must last this long (a client learns the lobby state just after it connects).")]
        [SerializeField] private float settleSec = 0.4f;

        private sealed class Voice
        {
            public AudioSource Source;
            public Mood Mood;
            public int Layer;
            public float Level;
        }

        private Voice[] _voices;
        private Mood _mood = Mood.Silence;
        private Mood _wanted = Mood.Silence;
        private float _wantedSince = float.NegativeInfinity;
        private float _overSince = -1f;

        private void Awake()
        {
            _voices = new Voice[3 + matchLayers.Length];
            _voices[0] = Add(menu, Mood.Menu, 0);
            _voices[1] = Add(victory, Mood.Victory, 0);
            _voices[2] = Add(defeat, Mood.Defeat, 0);
            for (int i = 0; i < matchLayers.Length; i++) _voices[3 + i] = Add(matchLayers[i], Mood.Match, i);
        }

        private Voice Add(AudioClip clip, Mood mood, int layer)
        {
            var source = gameObject.AddComponent<AudioSource>();
            source.clip = clip;
            source.loop = true;
            source.playOnAwake = false;
            source.spatialBlend = 0f;
            source.priority = 0; // never dropped for a sound effect
            source.volume = 0f;
            return new Voice { Source = source, Mood = mood, Layer = layer };
        }

        private void Update()
        {
            float now = Time.unscaledTime;
            Mood wanted = WantedMood(now);
            if (wanted != _wanted) { _wanted = wanted; _wantedSince = now; }
            if (_wanted != _mood && now - _wantedSince >= settleSec) Switch(_wanted);

            int layers = Layers();
            foreach (Voice v in _voices)
            {
                bool heard = v.Mood == _mood && v.Layer < layers;
                float fade = v.Mood == Mood.Match && _mood == Mood.Match ? layerFadeSec : moodFadeSec;
                v.Level = Mathf.MoveTowards(v.Level, heard ? 1f : 0f, Time.unscaledDeltaTime / Mathf.Max(0.01f, fade));
                v.Source.volume = v.Level * gain * AudioLevels.Music;
                if (v.Mood != _mood && v.Level <= 0f && v.Source.isPlaying) v.Source.Stop();
            }
        }

        private Mood WantedMood(float now)
        {
            MatchDirector director = MatchDirector.Current;
            if (director == null) return Mood.Match; // test scenes
            if (!director.Clock.IsOver) _overSince = -1f;
            if (!Net.IsOnline || director.InLobby) return Mood.Menu;
            if (!director.Clock.IsOver) return Mood.Match;
            if (_overSince < 0f) _overSince = now;
            if (now - _overSince < afterFallSec || LocalPlayer.Root == null) return Mood.Silence;
            return LocalPlayer.Root.GetComponent<PlayerMotor>().Team == director.Clock.Winner ? Mood.Victory : Mood.Defeat;
        }

        private static int Layers()
        {
            MatchPhase phase = MatchDirector.PhaseNow;
            return phase == MatchPhase.SuddenDeath ? 3 : phase == MatchPhase.Tension ? 2 : 1;
        }

        // All the voices of a mood start on the same sample: the layers never drift apart.
        private void Switch(Mood mood)
        {
            _mood = mood;
            double at = AudioSettings.dspTime + 0.1;
            foreach (Voice v in _voices)
            {
                if (v.Mood != mood) continue;
                v.Source.Stop();
                v.Level = 0f;
                v.Source.PlayScheduled(at);
            }
        }
    }
}
