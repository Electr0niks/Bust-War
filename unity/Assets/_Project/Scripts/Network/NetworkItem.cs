using BustWars.Game.Inventory;
using FishNet.Object;
using UnityEngine;

namespace BustWars.Game.Network
{
    /// <summary>
    /// M2: a world item seen by everyone. Its physics only runs on the host (NetworkTransform sends the
    /// result); on clients the body is kinematic and just follows. Impacts are announced to every client
    /// so all players hear and see them.
    /// </summary>
    [RequireComponent(typeof(WorldItem))]
    public sealed class NetworkItem : NetworkBehaviour
    {
        public override void OnStartClient()
        {
            base.OnStartClient();
            if (!IsServerInitialized) GetComponent<Rigidbody>().isKinematic = true;
        }

        /// <summary>Host only: tells every machine (the host included) to play this impact.</summary>
        public void AnnounceImpact(Vector3 point, float speed) => ImpactRpc(point, speed);

        [ObserversRpc]
        private void ImpactRpc(Vector3 point, float speed) => GetComponent<WorldItem>().PlayImpact(point, speed);
    }
}
