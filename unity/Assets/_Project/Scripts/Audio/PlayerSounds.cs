using BustWars.Game.Feel;
using BustWars.Game.Player;
using UnityEngine;

namespace BustWars.Game.Audio
{
    /// <summary>Footsteps, jump "hop" and landing thud with a little dust (docs/AUDIO_VFX.md, M1).</summary>
    public sealed class PlayerSounds : MonoBehaviour
    {
        [SerializeField] private PlayerMotor motor;
        [SerializeField] private CameraFeel cameraFeel;
        [SerializeField] private float hardLandingSpeed = 7f;

        private void OnEnable()
        {
            motor.Jumped += OnJumped;
            motor.Landed += OnLanded;
            cameraFeel.Footstep += OnFootstep;
        }

        private void OnDisable()
        {
            motor.Jumped -= OnJumped;
            motor.Landed -= OnLanded;
            cameraFeel.Footstep -= OnFootstep;
        }

        private void OnFootstep(float speed) => SfxPlayer.Play2D(Sfx.Step, Mathf.Lerp(0.15f, 0.35f, speed / 9f));

        private void OnJumped() => SfxPlayer.Play2D(Sfx.Hop, 0.4f);

        private void OnLanded(float impact)
        {
            if (impact < 1f) return; // touching down after a respawn or a step: no sound
            float k = Mathf.InverseLerp(2f, 15f, impact);
            SfxPlayer.Play2D(Sfx.Thud, 0.2f + 0.6f * k);
            if (impact > hardLandingSpeed)
                ImpactFx.Emit(Fx.Dust, transform.position + Vector3.up * 0.1f, 6, new Color(0.85f, 0.82f, 0.75f, 0.6f));
        }
    }
}
