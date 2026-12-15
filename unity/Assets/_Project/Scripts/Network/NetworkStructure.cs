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
        private readonly SyncVar<float> _fraction = new SyncVar<float>(1f);
        private Structure _structure;

        public Team Team => (Team)_team.Value;
        public float Fraction => _fraction.Value;

        private void Awake()
        {
            _structure = GetComponent<Structure>();
            _team.OnChange += OnTeamChanged;
            _fraction.OnChange += OnFractionChanged;
        }

        private void OnDestroy()
        {
            _team.OnChange -= OnTeamChanged;
            _fraction.OnChange -= OnFractionChanged;
        }

        public void SetFraction(float fraction)
        {
            if (IsServerInitialized) _fraction.Value = fraction;
        }

        private void OnFractionChanged(float previous, float next, bool asServer)
        {
            if (!asServer) _structure.ShowDamage();
        }

        public void AnnounceHit(UnityEngine.Vector3 point) => HitRpc(point);

        [ObserversRpc]
        private void HitRpc(UnityEngine.Vector3 point) => _structure.PlayHit(point);

        public void AnnounceBounce() => BounceRpc();

        [ObserversRpc]
        private void BounceRpc()
        {
            if (TryGetComponent(out Trampoline pad)) pad.PlayAnnounced();
        }

        public void AnnounceBreak() => BreakRpc();

        [ObserversRpc]
        private void BreakRpc() => _structure.PlayBreak();

        public void SetTeam(Team team)
        {
            if (IsServerInitialized) _team.Value = (int)team;
        }

        public override void OnStartClient()
        {
            base.OnStartClient();
            _structure.ApplyTeam(); // a player joining later sees the right colors and cracks
            _structure.ShowDamage();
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
