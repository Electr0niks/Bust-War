using BustWars.Core.Config;
using BustWars.Game.Audio;
using BustWars.Game.Config;
using BustWars.Game.Feel;
using UnityEngine;

namespace BustWars.Game.Player
{
    /// <summary>
    /// Feedback of a fall into the void (the movement simulation itself sends the player back to spawn,
    /// so host and client agree). Falling whistle and fade to black just before the teleport, then a "pop",
    /// a puff of smoke and the fade back in. Local player only.
    /// </summary>
    public sealed class FallRespawn : MonoBehaviour
    {
        private enum State { Playing, FadingOut, FadingIn }

        [SerializeField] private PlayerMotor motor;
        [SerializeField] private PlayerLook look;
        [SerializeField] private ScreenFade fade;
        [SerializeField] private AudioSource audioSource;
        [Tooltip("If the fall is cancelled (corrected by the host), the screen comes back after this long.")]
        [SerializeField] private float fadeOutTimeoutSec = 1.5f;

        private ArenaConfig _arena;
        private float _pitchVariation;
        private AudioClip _whistle;
        private AudioClip _pop;
        private State _state;
        private float _timer;

        /// <summary>Number of respawns since the scene started (debug overlay, tests).</summary>
        public int RespawnCount { get; private set; }

        private void Awake()
        {
            BalanceConfig balance = BalanceLoader.Current;
            if (balance == null || motor == null || look == null || fade == null)
            {
                Debug.LogError("FallRespawn: needs a BalanceLoader in the scene and all its references.", this);
                enabled = false;
                return;
            }
            _arena = balance.arena;
            _pitchVariation = balance.feel.soundPitchVariation;
            _whistle = ProceduralSfx.FallWhistle();
            _pop = ProceduralSfx.Pop();
        }

        private void OnEnable()
        {
            if (motor != null) motor.Respawned += OnRespawned;
        }

        private void OnDisable()
        {
            if (motor != null) motor.Respawned -= OnRespawned;
        }

        private void OnDestroy()
        {
            if (_whistle != null) Destroy(_whistle);
            if (_pop != null) Destroy(_pop);
        }

        private void Update()
        {
            switch (_state)
            {
                case State.Playing:
                    // Start the fade so the screen is black when the falling body crosses the death height.
                    float vy = motor.Velocity.y;
                    float margin = vy < 0f ? -vy * _arena.fallFadeOutSec : 0f;
                    if (vy < 0f && transform.position.y < _arena.deathHeightY + margin)
                    {
                        _state = State.FadingOut;
                        _timer = fadeOutTimeoutSec;
                        Play(_whistle);
                        fade.FadeOut(_arena.fallFadeOutSec);
                    }
                    break;
                case State.FadingOut:
                    _timer -= Time.deltaTime;
                    if (_timer <= 0f) BeginFadeIn(); // the fall never happened (host correction)
                    break;
                case State.FadingIn:
                    _timer -= Time.deltaTime;
                    if (_timer <= 0f) _state = State.Playing;
                    break;
            }
        }

        private void OnRespawned()
        {
            RespawnCount++;
            Transform home = motor.Home;
            if (home != null)
            {
                look.Face(home.eulerAngles.y);
                SpawnPoint point = home.GetComponent<SpawnPoint>();
                if (point != null && point.ArrivalPuff != null) point.ArrivalPuff.Play();
            }
            Play(_pop);
            BeginFadeIn();
        }

        private void BeginFadeIn()
        {
            _state = State.FadingIn;
            _timer = _arena.fallFadeInSec;
            fade.FadeIn(_arena.fallFadeInSec);
        }

        private void Play(AudioClip clip)
        {
            if (audioSource == null) return;
            audioSource.pitch = 1f + Random.Range(-_pitchVariation, _pitchVariation);
            audioSource.PlayOneShot(clip);
        }
    }
}
