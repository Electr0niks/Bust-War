using FishNet.Object;
using UnityEngine;

namespace BustWars.Game.Network
{
    /// <summary>
    /// M2: one per connected player. The owner's machine controls it (client-authoritative movement,
    /// synced by NetworkTransform); every other machine only sees its body.
    /// Host-checked movement with prediction comes in a later M2 step.
    /// </summary>
    [RequireComponent(typeof(PlayerRigToggle))]
    public sealed class NetworkPlayer : NetworkBehaviour
    {
        public override void OnStartClient()
        {
            base.OnStartClient();
            GetComponent<PlayerRigToggle>().SetLocal(IsOwner);
        }

        public override void OnStopClient()
        {
            base.OnStopClient();
            if (IsOwner) LocalPlayer.Clear(gameObject);
        }
    }
}
