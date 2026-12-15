using BustWars.Game.Network;
using UnityEngine;

namespace BustWars.Game.Bust
{
    /// <summary>
    /// On every player: walking into a bust pushes it back upright (bust.pushBackDegPerSec). The controller
    /// only reports this contact while it is trying to move into the bust, so leaning on it is enough.
    /// Only the machine that runs the rules applies it: offline, or the host, which simulates every
    /// player's movement anyway; clients send nothing (nothing to cheat with).
    /// </summary>
    public sealed class BustPusher : MonoBehaviour
    {
        private const float MaxStepSec = 0.1f;

        [SerializeField, Range(0f, 1f)] private float minFacing = 0.3f;

        private float _lastContact = -1f;

        private void OnControllerColliderHit(ControllerColliderHit hit)
        {
            if (!Net.HasAuthority) return;
            if (hit.normal.y > 0.5f) return; // ground contacts: the common case, skip the lookup
            var bust = hit.collider.GetComponentInParent<BustController>();
            if (bust == null || bust.HasFallen) return;

            Vector3 toBust = bust.transform.position - transform.position;
            toBust.y = 0f;
            Vector3 move = hit.moveDirection;
            move.y = 0f;
            if (move.sqrMagnitude < 1e-4f || Vector3.Dot(move.normalized, toBust.normalized) < minFacing) return;

            // Push for the real time spent leaning, however many simulation steps ran (frames, ticks, substeps).
            float now = Time.time;
            float dt = _lastContact < 0f ? 0f : Mathf.Min(now - _lastContact, MaxStepSec);
            _lastContact = now;
            if (dt > 0f) bust.Push(dt, GetComponent<Combat.PlayerVitals>());
        }
    }
}
