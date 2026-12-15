using BustWars.Game.Config;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace BustWars.Game.Audio
{
    /// <summary>
    /// Plays the M1 placeholder sounds in the world from a fixed pool of sources (no allocation per sound).
    /// Volume falls with distance; each play gets a small pitch variation (feel.soundPitchVariation).
    /// One per scene.
    /// </summary>
    [NoAutoStaticsCleanup] // Instance is reset by ResetStatics below.
    public sealed class SfxPlayer : MonoBehaviour
    {
        [SerializeField] private int poolSize = 24;
        [SerializeField] private float minDistance = 3f;
        [SerializeField] private float maxDistance = 60f;

        private AudioSource[] _pool;
        private int _next;
        private SfxBank _bank;
        private float _pitchVariation;

        public static SfxPlayer Instance { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => Instance = null;

        /// <summary>Plays a sound at a point; safe to call when no player exists (does nothing).</summary>
        public static void PlayAt(Sfx sfx, Vector3 position, float volume = 1f)
        {
            if (Instance != null) Instance.Play(sfx, position, volume, true);
        }

        /// <summary>Plays a non-positioned sound (the local player's own actions).</summary>
        public static void Play2D(Sfx sfx, float volume = 1f)
        {
            if (Instance != null) Instance.Play(sfx, Vector3.zero, volume, false);
        }

        /// <summary>The clip of a sound, for looping sources (magnet hum); null without a player in the scene.</summary>
        public static AudioClip Clip(Sfx sfx) => Instance != null ? Instance._bank[sfx] : null;

        private void Awake()
        {
            Instance = this;
            _bank = new SfxBank();
            if (BalanceLoader.Current == null) Debug.LogError("SfxPlayer: no BalanceLoader in the scene.", this);
            else _pitchVariation = BalanceLoader.Current.feel.soundPitchVariation;
            _pool = new AudioSource[poolSize];
            for (int i = 0; i < poolSize; i++)
            {
                var go = new GameObject($"Sfx_{i}");
                go.transform.SetParent(transform, false);
                var src = go.AddComponent<AudioSource>();
                src.playOnAwake = false;
                src.rolloffMode = AudioRolloffMode.Logarithmic;
                src.minDistance = minDistance;
                src.maxDistance = maxDistance;
                _pool[i] = src;
            }
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
            _bank?.Destroy();
        }

        private void Play(Sfx sfx, Vector3 position, float volume, bool spatial)
        {
            AudioSource src = _pool[_next];
            _next = (_next + 1) % _pool.Length;
            src.Stop();
            src.transform.position = position;
            src.spatialBlend = spatial ? 1f : 0f;
            src.pitch = 1f + Random.Range(-_pitchVariation, _pitchVariation);
            src.clip = _bank[sfx];
            src.volume = Mathf.Clamp01(volume) * AudioLevels.Of(sfx);
            src.Play();
        }
    }
}
