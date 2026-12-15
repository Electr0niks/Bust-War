using BustWars.Game.Network;
using UnityEngine;

namespace BustWars.Game.Bust
{
    /// <summary>
    /// On the player: walking into a bust pushes it back upright (bust.pushBackDegPerSec). The controller
    /// only reports this contact while it is trying to move into the bust, so leaning on it is enough.
    /// </summary>
    public sealed class BustPusher : MonoBehaviour
    {
        [SerializeField, Range(0f, 1f)] private float minFacing = 0.3f;

        private int _pushedFrame = -1;

        private void OnControllerColliderHit(ControllerColliderHit hit)
        {
            if (_pushedFrame == Time.frameCount) return; // once per frame, however many contacts
            if (hit.normal.y > 0.5f) return;             // ground contacts: the common case, skip the lookup
            var bust = hit.collider.GetComponentInParent<BustController>();
            if (bust == null || bust.HasFallen) return;

            Vector3 toBust = bust.transform.position - transform.position;
            toBust.y = 0f;
            Vector3 move = hit.moveDirection;
            move.y = 0f;
            if (move.sqrMagnitude < 1e-4f || Vector3.Dot(move.normalized, toBust.normalized) < minFacing) return;

            _pushedFrame = Time.frameCount;
            if (Net.IsOnline)
            {
                if (_actions == null) _actions = GetComponent<PlayerActions>();
                _actions.RequestPushBust(bust, Time.deltaTime); // the host decides
            }
            else bust.Push(Time.deltaTime);
        }

        private PlayerActions _actions;
    }
}
