using BustWars.Core.Config;
using BustWars.Game.Audio;
using BustWars.Game.Config;
using BustWars.Game.Feel;
using UnityEngine;

namespace BustWars.Game.Player
{
    /// <summary>
    /// M1 step 2: falling below the map sends the player back to the spawn point.
    /// Feedback: falling whistle and fade to black, then a "pop" and a puff of smoke on arrival.
    /// No death yet (HP arrive at M3): the player keeps everything.
    /// </summary>
    public sealed class FallRespawn : MonoBehaviour
    {
        private enum State { Playing, FadingOut, FadingIn }

        [SerializeField] private PlayerMotor motor;
        [SerializeField] private PlayerLook look;
        [SerializeField] private ScreenFade fade;
        [SerializeField] private AudioSource audioSource;

        private Transform _spawnPoint;
        private ParticleSystem _arrivalPuff;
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
            // The spawn point the player starts on is its home (a networked prefab cannot reference it).
            SpawnPoint home = SpawnPoint.Nearest(transform.position);
            _spawnPoint = home != null ? home.transform : null;
            _arrivalPuff = home != null ? home.ArrivalPuff : null;
            if (balance == null || _spawnPoint == null || motor == null || look == null || fade == null)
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
                    if (transform.position.y < _arena.deathHeightY) BeginFall();
                    break;
                case State.FadingOut:
                    _timer -= Time.deltaTime;
                    if (_timer <= 0f) Respawn();
                    break;
                case State.FadingIn:
                    _timer -= Time.deltaTime;
                    if (_timer <= 0f) _state = State.Playing;
                    break;
            }
        }

        private void BeginFall()
        {
            _state = State.FadingOut;
            _timer = _arena.fallFadeOutSec;
            Play(_whistle);
            fade.FadeOut(_arena.fallFadeOutSec);
        }

        private void Respawn()
        {
            motor.Teleport(_spawnPoint.position, Quaternion.Euler(0f, _spawnPoint.eulerAngles.y, 0f));
            look.Face(_spawnPoint.eulerAngles.y);
            RespawnCount++;

            _state = State.FadingIn;
            _timer = _arena.fallFadeInSec;
            fade.FadeIn(_arena.fallFadeInSec);
            Play(_pop);
            if (_arrivalPuff != null)
            {
                _arrivalPuff.transform.position = _spawnPoint.position;
                _arrivalPuff.Play();
            }
        }

        private void Play(AudioClip clip)
        {
            if (audioSource == null) return;
            audioSource.pitch = 1f + Random.Range(-_pitchVariation, _pitchVariation);
            audioSource.PlayOneShot(clip);
        }
    }
}
