using BustWars.Core.Match;
using BustWars.Game.Building;
using FishNet.Object;
using FishNet.Object.Synchronizing;

namespace BustWars.Game.Network
{
    /// <summary>M4: a placed piece's team (synced) and its landing, seen by everyone.</summary>
    [UnityEngine.RequireComponent(typeof(Structure))]
    public sealed class NetworkStructure : NetworkBehaviour
    {
        private readonly SyncVar<int> _team = new SyncVar<int>();
        private Structure _structure;

        public Team Team => (Team)_team.Value;

        private void Awake()
        {
            _structure = GetComponent<Structure>();
            _team.OnChange += OnTeamChanged;
        }

        private void OnDestroy() => _team.OnChange -= OnTeamChanged;

        public void SetTeam(Team team)
        {
            if (IsServerInitialized) _team.Value = (int)team;
        }

        public override void OnStartClient()
        {
            base.OnStartClient();
            _structure.ApplyTeam(); // a player joining later sees the right colors
        }

        private void OnTeamChanged(int previous, int next, bool asServer)
        {
            if (!asServer) _structure.ApplyTeam();
        }

        public void AnnouncePlaced() => PlacedRpc();

        [ObserversRpc]
        private void PlacedRpc() => _structure.PlayPlaced();
    }
}
