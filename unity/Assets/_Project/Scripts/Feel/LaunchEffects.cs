using BustWars.Game.Audio;
using BustWars.Game.Player;
using UnityEngine;

namespace BustWars.Game.Feel
{
    /// <summary>
    /// Launch pad flight feedback on the player (docs/AUDIO_VFX.md): wind sound and a wind trail
    /// while flying. The field of view kick is in CameraFeel.
    /// </summary>
    public sealed class LaunchEffects : MonoBehaviour
    {
        [SerializeField] private PlayerMotor motor;
        [SerializeField] private AudioSource windSource;
        [SerializeField] private TrailRenderer trail;
        [SerializeField] private float windVolume = 0.6f;
        [SerializeField] private float windFadeSpeed = 4f;

        private AudioClip _wind;

        private void Awake()
        {
            _wind = ProceduralSfx.WindLoop();
            windSource.clip = _wind;
            windSource.loop = true;
            windSource.volume = 0f;
            trail.emitting = false;
        }

        private void OnDestroy()
        {
            if (_wind != null) Destroy(_wind);
        }

        private void Update()
        {
            bool flying = motor.Model != null && motor.Model.Launched;
            trail.emitting = flying;

            float target = flying ? windVolume : 0f;
            windSource.volume = Mathf.MoveTowards(windSource.volume, target, windFadeSpeed * Time.deltaTime);
            if (windSource.volume > 0f && !windSource.isPlaying) windSource.Play();
            else if (windSource.volume <= 0f && windSource.isPlaying) windSource.Stop();
        }
    }
}
