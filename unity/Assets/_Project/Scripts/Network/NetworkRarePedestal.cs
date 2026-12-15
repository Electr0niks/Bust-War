using BustWars.Game.Match;
using FishNet.Object;

namespace BustWars.Game.Network
{
    /// <summary>M3: the center pedestal's announcements reach every player.</summary>
    [UnityEngine.RequireComponent(typeof(RarePedestal))]
    public sealed class NetworkRarePedestal : NetworkBehaviour
    {
        public void AnnounceSpawn(string itemId) => SpawnRpc(itemId);

        [ObserversRpc]
        private void SpawnRpc(string itemId) => GetComponent<RarePedestal>().PlaySpawned(itemId);
    }
}
