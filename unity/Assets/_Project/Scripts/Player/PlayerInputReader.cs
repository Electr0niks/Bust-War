using UnityEngine;
using UnityEngine.InputSystem;

namespace BustWars.Game.Player
{
    /// <summary>
    /// Keyboard and mouse input. Keys are physical positions: ZQSD on AZERTY is WASD on QWERTY.
    /// Actions are built in code for M1; remapping (GDD section 4) will save binding overrides later.
    /// </summary>
    public sealed class PlayerInputReader : MonoBehaviour
    {
        private InputAction _move;
        private InputAction _look;
        private InputAction _jump;
        private InputAction _sprint;
        private InputAction _crouch;
        private InputAction _attack;
        private InputAction _charge;
        private InputAction _interact;
        private InputAction _drop;
        private InputAction _rotate;
        private InputAction _scroll;
        private InputAction _cancel;
        private readonly InputAction[] _slots = new InputAction[5];
        private InputAction[] _all;

        /// <summary>
        /// A menu (the shop) has the mouse: no looking, hitting, picking up or changing slots,
        /// only walking and closing it. Set by the menu that opens.
        /// </summary>
        public bool MenuOpen { get; set; }

        public Vector2 Move => _move.ReadValue<Vector2>();
        public Vector2 LookDelta => MenuOpen ? Vector2.zero : _look.ReadValue<Vector2>();
        public bool JumpPressed => !MenuOpen && _jump.WasPressedThisFrame();
        public bool SprintHeld => _sprint.IsPressed();
        public bool CrouchHeld => _crouch.IsPressed();
        public bool CrouchPressed => _crouch.WasPressedThisFrame();
        public bool AttackPressed => !MenuOpen && _attack.WasPressedThisFrame();
        public bool ChargeHeld => !MenuOpen && _charge.IsPressed();
        public bool ChargeReleased => !MenuOpen && _charge.WasReleasedThisFrame();
        public bool InteractPressed => !MenuOpen && _interact.WasPressedThisFrame();
        /// <summary>The interact key even while a menu is open (it also closes the shop).</summary>
        public bool InteractPressedInMenu => _interact.WasPressedThisFrame();
        public bool RotatePressed => !MenuOpen && _rotate.WasPressedThisFrame();
        public bool DropPressed => !MenuOpen && _drop.WasPressedThisFrame();
        public bool CancelPressed => _cancel.WasPressedThisFrame();

        /// <summary>-1, 0 or +1 notches of the mouse wheel this frame (down = next slot).</summary>
        public int ScrollSteps
        {
            get
            {
                if (MenuOpen) return 0;
                float y = _scroll.ReadValue<Vector2>().y;
                return y > 0.01f ? -1 : y < -0.01f ? 1 : 0;
            }
        }

        /// <summary>Slot key pressed this frame (0..4), or -1.</summary>
        public int SlotPressed
        {
            get
            {
                if (MenuOpen) return -1;
                for (int i = 0; i < _slots.Length; i++)
                    if (_slots[i].WasPressedThisFrame()) return i;
                return -1;
            }
        }

        private void Awake()
        {
            _move = new InputAction("Move", InputActionType.Value);
            _move.AddCompositeBinding("2DVector")
                .With("Up", "<Keyboard>/w")
                .With("Down", "<Keyboard>/s")
                .With("Left", "<Keyboard>/a")
                .With("Right", "<Keyboard>/d");

            _look = new InputAction("Look", InputActionType.Value, "<Mouse>/delta");
            _jump = new InputAction("Jump", InputActionType.Button, "<Keyboard>/space");
            _sprint = new InputAction("Sprint", InputActionType.Button, "<Keyboard>/leftShift");
            _sprint.AddBinding("<Keyboard>/rightShift");
            _crouch = new InputAction("Crouch", InputActionType.Button, "<Keyboard>/leftCtrl");
            _crouch.AddBinding("<Keyboard>/c");
            _attack = new InputAction("Attack", InputActionType.Button, "<Mouse>/leftButton");
            _charge = new InputAction("Charge", InputActionType.Button, "<Mouse>/rightButton");
            _interact = new InputAction("Interact", InputActionType.Button, "<Keyboard>/e");
            _drop = new InputAction("Drop", InputActionType.Button, "<Keyboard>/g");
            _rotate = new InputAction("Rotate", InputActionType.Button, "<Keyboard>/r");
            _scroll = new InputAction("Scroll", InputActionType.Value, "<Mouse>/scroll");
            _cancel = new InputAction("Cancel", InputActionType.Button, "<Keyboard>/escape");
            // Number row by physical position: "1" on QWERTY is "&" on AZERTY, same key.
            for (int i = 0; i < _slots.Length; i++)
                _slots[i] = new InputAction($"Slot{i + 1}", InputActionType.Button, $"<Keyboard>/{i + 1}");

            _all = new[] { _move, _look, _jump, _sprint, _crouch, _attack, _charge, _interact, _drop, _rotate, _scroll, _cancel,
                _slots[0], _slots[1], _slots[2], _slots[3], _slots[4] };
        }

        private void OnEnable()
        {
            foreach (InputAction a in _all) a.Enable();
        }

        private void OnDisable()
        {
            foreach (InputAction a in _all) a.Disable();
        }

        private void OnDestroy()
        {
            foreach (InputAction a in _all) a.Dispose();
        }
    }
}
