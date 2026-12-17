using UnityEngine;

namespace BustWars.Game.Player
{
    /// <summary>
    /// Keyboard and mouse input of the local player, read from the shared, remappable keys (PlayerControls),
    /// with the states that block them (shop, pause, lobby, end of match).
    /// </summary>
    public sealed class PlayerInputReader : MonoBehaviour
    {
        private int _cancelConsumedFrame = -1;

        /// <summary>
        /// A menu (the shop) has the mouse: no looking, hitting, picking up or changing slots,
        /// only walking and closing it. Set by the menu that opens.
        /// </summary>
        public bool MenuOpen { get; set; }

        /// <summary>The match is over (replay and results) or in the lobby: no control at all.</summary>
        public bool Locked { get; set; }

        /// <summary>The pause menu is open: the game goes on, but this player stands still.</summary>
        public bool Paused { get; set; }

        private bool Blocked => MenuOpen || Locked || Paused;
        private bool Frozen => Locked || Paused;

        public Vector2 Move => Frozen ? Vector2.zero : PlayerControls.Move.ReadValue<Vector2>();
        public Vector2 LookDelta => Blocked ? Vector2.zero : PlayerControls.Look.ReadValue<Vector2>();
        public bool JumpPressed => !Blocked && PlayerControls.Jump.WasPressedThisFrame();
        public bool SprintHeld => !Frozen && PlayerControls.Sprint.IsPressed();
        public bool CrouchHeld => !Frozen && PlayerControls.Crouch.IsPressed();
        public bool CrouchPressed => !Frozen && PlayerControls.Crouch.WasPressedThisFrame();
        public bool AttackPressed => !Blocked && PlayerControls.Attack.WasPressedThisFrame();
        public bool ChargeHeld => !Blocked && PlayerControls.Charge.IsPressed();
        public bool ChargeReleased => !Blocked && PlayerControls.Charge.WasReleasedThisFrame();
        public bool InteractPressed => !Blocked && PlayerControls.Interact.WasPressedThisFrame();
        public bool InteractHeld => !Blocked && PlayerControls.Interact.IsPressed();
        /// <summary>The interact key even while a menu is open (it also closes the shop).</summary>
        public bool InteractPressedInMenu => !Frozen && PlayerControls.Interact.WasPressedThisFrame();
        public bool RotatePressed => !Blocked && PlayerControls.Rotate.WasPressedThisFrame();
        public bool DropPressed => !Blocked && PlayerControls.Drop.WasPressedThisFrame();

        /// <summary>
        /// Escape pressed this frame and not used yet by another menu: the first caller gets it
        /// (the shop closes without the pause menu opening in the same frame).
        /// </summary>
        public bool ConsumeCancel()
        {
            if (!PlayerControls.Cancel.WasPressedThisFrame() || _cancelConsumedFrame == Time.frameCount) return false;
            _cancelConsumedFrame = Time.frameCount;
            return true;
        }

        /// <summary>-1, 0 or +1 notches of the mouse wheel this frame (down = next slot).</summary>
        public int ScrollSteps
        {
            get
            {
                if (Blocked) return 0;
                float y = PlayerControls.Scroll.ReadValue<Vector2>().y;
                return y > 0.01f ? -1 : y < -0.01f ? 1 : 0;
            }
        }

        /// <summary>Slot key pressed this frame (0..5), or -1.</summary>
        public int SlotPressed
        {
            get
            {
                if (Blocked) return -1;
                for (int i = 0; i < PlayerControls.Slots.Length; i++)
                    if (PlayerControls.Slots[i].WasPressedThisFrame()) return i;
                return -1;
            }
        }

        // Only the local player's reader is ever enabled (PlayerRigToggle), so it owns the shared keys.
        private void OnEnable() => PlayerControls.Map.Enable();

        private void OnDisable() => PlayerControls.Map.Disable();
    }
}
