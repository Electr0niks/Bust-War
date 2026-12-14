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
        private InputAction _cancel;

        public Vector2 Move => _move.ReadValue<Vector2>();
        public Vector2 LookDelta => _look.ReadValue<Vector2>();
        public bool JumpPressed => _jump.WasPressedThisFrame();
        public bool SprintHeld => _sprint.IsPressed();
        public bool CrouchHeld => _crouch.IsPressed();
        public bool CrouchPressed => _crouch.WasPressedThisFrame();
        public bool AttackPressed => _attack.WasPressedThisFrame();
        public bool CancelPressed => _cancel.WasPressedThisFrame();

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
            _cancel = new InputAction("Cancel", InputActionType.Button, "<Keyboard>/escape");
        }

        private void OnEnable()
        {
            _move.Enable(); _look.Enable(); _jump.Enable(); _sprint.Enable();
            _crouch.Enable(); _attack.Enable(); _cancel.Enable();
        }

        private void OnDisable()
        {
            _move.Disable(); _look.Disable(); _jump.Disable(); _sprint.Disable();
            _crouch.Disable(); _attack.Disable(); _cancel.Disable();
        }

        private void OnDestroy()
        {
            _move.Dispose(); _look.Dispose(); _jump.Dispose(); _sprint.Dispose();
            _crouch.Dispose(); _attack.Dispose(); _cancel.Dispose();
        }
    }
}
