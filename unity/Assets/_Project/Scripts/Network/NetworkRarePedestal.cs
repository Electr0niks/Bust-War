using BustWars.Game.Match;
using FishNet.Object;

namespace BustWars.Game.Network
{
    /// <summary>M3: the center pedestal's announcements reach every player.</summary>
    [UnityEngine.RequireComponent(typeof(RarePedestal))]
    public sealed class NetworkRarePedestal : NetworkBehaviour
    {
        public void AnnounceSpawn(string itemId) => SpawnRpc(itemId);

        /// <summary>A rare item's effect, carried by this object that is never despawned.</summary>
        public void AnnounceFx(Combat.RareFx kind, UnityEngine.Vector3 a, UnityEngine.Vector3 b) => FxRpc((int)kind, a, b);

        [ObserversRpc]
        private void FxRpc(int kind, UnityEngine.Vector3 a, UnityEngine.Vector3 b) => Combat.RareItemFx.Play((Combat.RareFx)kind, a, b);

        [ObserversRpc]
        private void SpawnRpc(string itemId) => GetComponent<RarePedestal>().PlaySpawned(itemId);
    }
}
