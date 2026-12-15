using BustWars.Core.Economy;
using BustWars.Core.Match;
using BustWars.Game.Economy;
using FishNet.Object;
using FishNet.Object.Synchronizing;

namespace BustWars.Game.Network
{
    /// <summary>M3: team purchases seen by everyone. The host decides; late joiners get the flags.</summary>
    [UnityEngine.RequireComponent(typeof(TeamEconomy))]
    public sealed class NetworkTeamEconomy : NetworkBehaviour
    {
        private readonly SyncVar<int> _flags = new SyncVar<int>();

        public int Flags => _flags.Value;

        public void Publish(int flags, Team team, TeamUpgrade upgrade)
        {
            if (!IsServerInitialized) return;
            _flags.Value = flags;
            if (upgrade != TeamUpgrade.None) BoughtRpc((int)team, (int)upgrade);
        }

        [ObserversRpc]
        private void BoughtRpc(int team, int upgrade) => GetComponent<TeamEconomy>().PlayBought((Team)team, (TeamUpgrade)upgrade);
    }
}
