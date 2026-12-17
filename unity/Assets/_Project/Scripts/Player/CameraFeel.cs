using System;
using BustWars.Core.Config;
using BustWars.Game.Config;
using BustWars.Game.Settings;
using UnityEngine;

namespace BustWars.Game.Player
{
    /// <summary>
    /// Makes the first-person view feel alive but never heavy (GDD section 4, "Vivant"):
    /// eye height (crouch), head bob, strafe tilt, landing dip, smooth steps, sprint FOV kick.
    /// Sits on the camera rig (parent of the pitch pivot). Every effect can be scaled down by the
    /// player's comfort settings (multipliers below, times "reduce camera effects"); the FOV is a setting too.
    /// </summary>
    public sealed class CameraFeel : MonoBehaviour
    {
        [SerializeField] private PlayerMotor motor;
        [SerializeField] private Camera view;
        [SerializeField] private float standEyeHeight = 1.62f;
        [SerializeField] private float crouchEyeHeight = 1.12f;
        [SerializeField] private float strideM = 1.25f;
        [SerializeField] private float bobAmplitudeM = 0.05f;
        [SerializeField] private float hardLandingSpeed = 6f;
        [SerializeField] private float slideRollDeg = 2f;

        [Header("Comfort settings (0 = off)")]
        [SerializeField, Range(0f, 1f)] private float bobSetting = 1f;
        [SerializeField, Range(0f, 1f)] private float tiltSetting = 1f;
        [SerializeField, Range(0f, 1f)] private float fovKickSetting = 1f;

        private FeelConfig _feel;
        private MovementConfig _move;
        private float _eye;
        private float _phase;
        private float _bobWeight;
        private float _dip;
        private float _stepOffset;
        private float _roll;
        private Vector3 _slip; // left to glide after a correction from the host, in the world
        private Vector3 _lastBase;
        private float _fov;

        /// <summary>Raised on each footstep with the horizontal speed (for footstep sounds).</summary>
        public event Action<float> Footstep;

        /// <summary>0..1 walking cycle weight and phase, for the weapon bob.</summary>
        public float BobWeight => _bobWeight;
        public float Phase => _phase;

        private void Awake()
        {
            BalanceConfig balance = BalanceLoader.Current;
            if (balance == null) { enabled = false; return; }
            _feel = balance.feel;
            _move = balance.movement;
            _eye = standEyeHeight;
            _fov = SettingsStore.Current.fov;
        }

        private void OnEnable()
        {
            if (motor != null) motor.Landed += OnLanded;
        }

        private void OnDisable()
        {
            if (motor != null) motor.Landed -= OnLanded;
        }

        private void OnLanded(float impact)
        {
            if (impact > hardLandingSpeed)
                _dip = Mathf.Min(_feel.landingDipMaxM, (impact - hardLandingSpeed) * 0.02f + 0.04f);
        }

        private void LateUpdate()
        {
            float dt = Time.deltaTime;
            var m = motor.Model;
            Vector3 v = motor.Velocity;
            float hs = new Vector2(v.x, v.z).magnitude;

            // Eye height follows crouch smoothly.
            float eyeTarget = m.Crouched ? crouchEyeHeight : standEyeHeight;
            _eye = Mathf.Lerp(_eye, eyeTarget, 1f - Mathf.Exp(-dt * 18f));

            // Walking cycle and footsteps.
            bool walking = m.Grounded && !m.Sliding && hs > 0.5f;
            if (walking)
            {
                int before = Mathf.FloorToInt(_phase / Mathf.PI);
                _phase += hs * dt / strideM * Mathf.PI;
                if (Mathf.FloorToInt(_phase / Mathf.PI) != before) Footstep?.Invoke(hs);
            }
            float bobTarget = walking ? Mathf.Min(1f, hs / _move.sprintSpeed) : 0f;
            _bobWeight = Mathf.Lerp(_bobWeight, bobTarget, 1f - Mathf.Exp(-dt * 9f));
            float comfort = SettingsStore.Current.CameraEffects;
            float bob = bobAmplitudeM * _feel.headBob * bobSetting * comfort * _bobWeight;

            // Steps glide, landings dip.
            _stepOffset += motor.ConsumeStepDelta();
            _stepOffset *= Mathf.Exp(-dt * _feel.stepSmoothing);
            _dip *= Mathf.Exp(-dt * 10f);

            // A knockback decided by the host moves the player at once: the view follows smoothly instead of jumping.
            Vector3 at = transform.parent.position;
            if (motor.JustCorrected)
            {
                Vector3 jump = at - _lastBase - v * dt;
                _slip = jump.magnitude < _feel.correctionMaxM ? Vector3.ClampMagnitude(_slip - jump, _feel.correctionMaxM) : Vector3.zero;
            }
            _lastBase = at;
            _slip *= Mathf.Exp(-dt * _feel.correctionSmoothing);

            transform.localPosition = transform.parent.InverseTransformVector(_slip) + new Vector3(
                Mathf.Cos(_phase) * bob * 0.5f,
                _eye - _stepOffset - _dip - Mathf.Abs(Mathf.Sin(_phase)) * bob + bob * 0.5f,
                0f);

            // Strafe tilt (and a little more while sliding).
            float lateral = Vector3.Dot(v, motor.transform.right);
            float rollTarget = (-lateral / _move.sprintSpeed * _feel.strafeTiltDeg - (m.Sliding ? slideRollDeg : 0f)) * tiltSetting * comfort;
            _roll = Mathf.Lerp(_roll, rollTarget, 1f - Mathf.Exp(-dt * 10f));
            view.transform.localRotation = Quaternion.Euler(0f, 0f, _roll);

            // Wider view while sprinting fast, and more during a launch pad flight.
            bool sprintingFast = m.Sprinting && hs > _move.walkSpeed + 0.5f;
            float kick = m.Launched ? _feel.launchFovKickDeg : sprintingFast ? _feel.sprintFovKickDeg : 0f;
            float fovTarget = SettingsStore.Current.fov + kick * fovKickSetting * comfort;
            _fov = Mathf.Lerp(_fov, fovTarget, 1f - Mathf.Exp(-dt * 8f));
            view.fieldOfView = _fov;
        }
    }
}
