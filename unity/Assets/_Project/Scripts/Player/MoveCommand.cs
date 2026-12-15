using UnityEngine;

namespace BustWars.Game.Player
{
    /// <summary>The movement keys of one step (held keys and one-shot presses), as sent to the host online.</summary>
    public struct MoveCommand
    {
        public Vector2 Move;        // ZQSD / WASD, -1..1 on each axis
        public bool Sprint;
        public bool CrouchHeld;
        public bool Jump;           // pressed since the last step
        public bool CrouchPressed;  // pressed since the last step (starts a slide)
    }
}
