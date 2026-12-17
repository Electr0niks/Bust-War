using BustWars.Game.Settings;
using UnityEngine;

namespace BustWars.Game.Player
{
    /// <summary>
    /// Raw mouse look (GDD section 4): no smoothing, no acceleration, the view follows the hand exactly.
    /// Yaw turns the body, pitch turns the camera pivot. Sensitivity and inverted Y come from the settings.
    /// Escape belongs to the pause menu; a click takes the mouse back after an Alt-Tab.
    /// </summary>
    [DefaultExecutionOrder(-10)] // before PlayerMotor, so movement uses this frame's yaw
    public sealed class PlayerLook : MonoBehaviour
    {
        // Degrees per mouse count, the usual value of PC shooters: sensitivity 1 feels familiar.
        private const float DegreesPerCount = 0.022f;

        [SerializeField] private PlayerInputReader input;
        [SerializeField] private Transform pitchPivot;
        [Tooltip("Everything drawn of the player, moved by the network smoothing.")]
        [SerializeField] private Transform graphics;

        private bool _started;
        private float _yaw;
        private float _pitch;

        /// <summary>Where the player looks. Not the body's own rotation: the network turns it back for a moment while it
        /// replays older moves.</summary>
        public float Yaw => _started ? _yaw : transform.eulerAngles.y;

        /// <summary>The player as drawn on this machine (a little behind the rules for someone else's player).</summary>
        public Transform Drawn => graphics != null ? graphics : transform;

        private void Start()
        {
            _started = true;
            _yaw = transform.eulerAngles.y;
            LockCursor(true);
        }

        private void Update()
        {
            if (input.MenuOpen || input.Paused) return; // the menu owns the cursor
            if (!UI.PauseView.Exists && input.ConsumeCancel()) LockCursor(false); // scenes without a pause menu
            else if (input.AttackPressed && Cursor.lockState != CursorLockMode.Locked) LockCursor(true);
            if (Cursor.lockState != CursorLockMode.Locked) return;

            var settings = SettingsStore.Current;
            Vector2 d = input.LookDelta * (settings.sensitivity * DegreesPerCount);
            _yaw += d.x;
            _pitch = Mathf.Clamp(_pitch + (settings.invertY ? d.y : -d.y), -89f, 89f);
            transform.rotation = Quaternion.Euler(0f, _yaw, 0f);
            pitchPivot.localRotation = Quaternion.Euler(_pitch, 0f, 0f);
        }

        // The network smoothing keeps the old facing of the graphics when the body is turned during a tick (respawn,
        // swap ball): the view would stay turned from the body and the keys would push the wrong way.
        private void LateUpdate()
        {
            if (graphics != null) graphics.localRotation = Quaternion.identity;
        }

        /// <summary>Points the view along a yaw, level with the horizon (respawn).</summary>
        public void Face(float yawDeg)
        {
            _started = true;
            _yaw = yawDeg;
            _pitch = 0f;
            transform.rotation = Quaternion.Euler(0f, _yaw, 0f);
            pitchPivot.localRotation = Quaternion.identity;
        }

        public static void LockCursor(bool locked)
        {
            Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !locked;
        }
    }
}
