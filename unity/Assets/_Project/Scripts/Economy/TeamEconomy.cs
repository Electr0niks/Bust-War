using System;
using BustWars.Core.Economy;
using BustWars.Core.Match;
using BustWars.Game.Bust;
using BustWars.Game.Network;
using UnityEngine;

namespace BustWars.Game.Economy
{
    /// <summary>
    /// M3 step 3: what each team bought for everyone (GDD section 8): the upgraded base generator and the
    /// reinforced pedestal. The rules (offline or host) apply them; online, clients read the host's state.
    /// </summary>
    public sealed class TeamEconomy : MonoBehaviour
    {
        [SerializeField] private BustController blueBust;
        [SerializeField] private BustController orangeBust;

        private int _flags; // bit per (team, upgrade), see Bit
        private NetworkTeamEconomy _net;
        private FishNet.Object.NetworkObject _netObject;

        // NetworkBehaviour.IsSpawned throws before the network has started: ask the NetworkObject.
        private bool NetSpawned => _netObject != null && _netObject.IsSpawned;

        /// <summary>A team bought an upgrade (raised on every machine).</summary>
        public event Action<Team, TeamUpgrade> Bought;

        private void Awake()
        {
            _net = GetComponent<NetworkTeamEconomy>();
            _netObject = GetComponent<FishNet.Object.NetworkObject>();
        }

        private int Flags => _net != null && NetSpawned && !Net.HasAuthority ? _net.Flags : _flags;

        public bool Has(Team team, TeamUpgrade upgrade) => upgrade != TeamUpgrade.None && (Flags & Bit(team, upgrade)) != 0;

        private static int Bit(Team team, TeamUpgrade upgrade) => 1 << ((int)team * 4 + (int)upgrade);

        /// <summary>Rules: the team now has the upgrade (the reinforced pedestal changes its bust's rules).</summary>
        public void AuthorityApply(Team team, TeamUpgrade upgrade)
        {
            if (upgrade == TeamUpgrade.None || Has(team, upgrade)) return;
            _flags |= Bit(team, upgrade);
            if (upgrade == TeamUpgrade.ReinforcedPedestal)
            {
                BustController bust = team == Team.Blue ? blueBust : orangeBust;
                if (bust != null) bust.SetReinforced(true);
            }
            if (_net != null && NetSpawned) _net.Publish(_flags, team, upgrade);
            else PlayBought(team, upgrade);
        }

        /// <summary>Rules, rematch: no team upgrade any more (the reinforced pedestals go back to normal).</summary>
        public void AuthorityReset()
        {
            _flags = 0;
            if (blueBust != null) blueBust.SetReinforced(false);
            if (orangeBust != null) orangeBust.SetReinforced(false);
            if (_net != null && NetSpawned) _net.Publish(_flags, Team.Blue, TeamUpgrade.None);
        }

        /// <summary>Every machine: the purchase is announced.</summary>
        public void PlayBought(Team team, TeamUpgrade upgrade) => Bought?.Invoke(team, upgrade);
    }
}
