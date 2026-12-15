using BustWars.Game.Combat;
using FishNet.Object;
using UnityEngine;

namespace BustWars.Game.Network
{
    /// <summary>
    /// M3: an arrow seen by everyone. Its flight only runs on the host (NetworkTransform sends it); on clients
    /// the body is kinematic and follows. Landings are announced so every player hears them.
    /// </summary>
    [RequireComponent(typeof(Arrow))]
    public sealed class NetworkArrow : NetworkBehaviour
    {
        public override void OnStartClient()
        {
            base.OnStartClient();
            if (!IsServerInitialized) GetComponent<Rigidbody>().isKinematic = true;
        }

        public void AnnounceImpact(Vector3 point, bool hitPlayer) => ImpactRpc(point, hitPlayer);

        [ObserversRpc]
        private void ImpactRpc(Vector3 point, bool hitPlayer) => GetComponent<Arrow>().PlayImpact(point, hitPlayer);
    }
}
