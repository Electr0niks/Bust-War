using BustWars.Core.Match;
using BustWars.Game.Match;
using FishNet.Object;
using FishNet.Object.Synchronizing;

namespace BustWars.Game.Network
{
    /// <summary>M5: the host's match clock, sent about once a second; late joiners get it on arrival.</summary>
    [UnityEngine.RequireComponent(typeof(MatchDirector))]
    public sealed class NetworkMatch : NetworkBehaviour
    {
        private readonly SyncVar<float> _elapsed = new SyncVar<float>();
        private readonly SyncVar<int> _result = new SyncVar<int>(-1); // -1 while playing, else the winning team
        private readonly SyncVar<bool> _lobby = new SyncVar<bool>(true);
        private readonly SyncVar<int> _teamSize = new SyncVar<int>(2);
        private readonly SyncVar<bool> _training = new SyncVar<bool>();
        private readonly SyncVar<string> _titles = new SyncVar<string>(string.Empty); // one "title<TAB>name" per line

        public void Publish(float elapsedSec, bool isOver, Team winner, string titles, bool inLobby, int teamSize, bool training)
        {
            if (!IsServerInitialized) return;
            _elapsed.Value = elapsedSec;
            _lobby.Value = inLobby;
            _teamSize.Value = teamSize;
            _training.Value = training;
            _titles.Value = titles ?? string.Empty; // before the result: clients read both when the result changes
            _result.Value = isOver ? (int)winner : -1;
        }

        /// <summary>Host: a moment for the Steam timeline; each client checks whether it involves its own player.</summary>
        public void AnnounceMoment(MomentKind kind, int actorOwner, int targetOwner, Team team) =>
            MomentRpc((byte)kind, actorOwner, targetOwner, (byte)team);

        [ObserversRpc]
        private void MomentRpc(byte kind, int actorOwner, int targetOwner, byte team)
        {
            int me = ClientManager.Connection != null ? ClientManager.Connection.ClientId : -2;
            MatchMoments.Deliver((MomentKind)kind, actorOwner >= 0 && actorOwner == me, targetOwner >= 0 && targetOwner == me, (Team)team);
        }

        public override void OnStartServer()
        {
            base.OnStartServer();
            GetComponent<MatchDirector>().AuthorityOpenLobby();
        }

        public override void OnStartClient()
        {
            base.OnStartClient();
            _elapsed.OnChange += OnElapsed;
            _result.OnChange += OnResult;
            _titles.OnChange += OnTitles;
            _lobby.OnChange += OnLobby;
            _teamSize.OnChange += OnTeamSize;
            _training.OnChange += OnTraining;
            Apply();
        }

        public override void OnStopClient()
        {
            base.OnStopClient();
            _elapsed.OnChange -= OnElapsed;
            _result.OnChange -= OnResult;
            _titles.OnChange -= OnTitles;
            _lobby.OnChange -= OnLobby;
            _teamSize.OnChange -= OnTeamSize;
            _training.OnChange -= OnTraining;
        }

        private void OnElapsed(float previous, float next, bool asServer) { if (!asServer) Apply(); }
        private void OnResult(int previous, int next, bool asServer) { if (!asServer) Apply(); }
        private void OnTitles(string previous, string next, bool asServer) { if (!asServer) Apply(); }
        private void OnLobby(bool previous, bool next, bool asServer) { if (!asServer) Apply(); }
        private void OnTeamSize(int previous, int next, bool asServer) { if (!asServer) Apply(); }
        private void OnTraining(bool previous, bool next, bool asServer) { if (!asServer) Apply(); }

        private void Apply()
        {
            if (IsServerInitialized) return;
            GetComponent<MatchDirector>().Follow(_elapsed.Value, _result.Value >= 0, (Team)System.Math.Max(0, _result.Value), _titles.Value, _lobby.Value, _teamSize.Value, _training.Value);
        }
    }
}
