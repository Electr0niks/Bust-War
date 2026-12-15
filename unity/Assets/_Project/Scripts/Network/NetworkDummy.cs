using BustWars.Game.Combat;
using FishNet.Object;
using UnityEngine;

namespace BustWars.Game.Network
{
    /// <summary>M2: the training dummy's physics runs on the host; clients follow it and hear its scream.</summary>
    [RequireComponent(typeof(TrainingDummy))]
    public sealed class NetworkDummy : NetworkBehaviour
    {
        public override void OnStartClient()
        {
            base.OnStartClient();
            if (!IsServerInitialized) GetComponent<Rigidbody>().isKinematic = true;
        }

        public void AnnounceKnockDown() => KnockDownRpc();

        [ObserversRpc]
        private void KnockDownRpc() => GetComponent<TrainingDummy>().PlayKnockDownFeedback();
    }
}
