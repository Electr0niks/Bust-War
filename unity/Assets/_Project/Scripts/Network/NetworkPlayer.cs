using BustWars.Game.Match;
using BustWars.Game.Player;
using FishNet.Object;
using FishNet.Object.Synchronizing;
using UnityEngine;

namespace BustWars.Game.Network
{
    /// <summary>
    /// M2: one per connected player. The owner's machine controls it; every other machine only sees its body.
    /// M5: also the player's name (Steam name, or "Joueur N" without Steam), base (team) and "ready" state in
    /// the lobby. The host decides; players only ask.
    /// </summary>
    [RequireComponent(typeof(PlayerRigToggle))]
    public sealed class NetworkPlayer : NetworkBehaviour
    {
        private const int MaxNameLength = 24;

        private readonly SyncVar<string> _name = new SyncVar<string>(string.Empty);
        private readonly SyncVar<int> _home = new SyncVar<int>(-1); // index in SpawnPoint.Sorted(), -1: where it appeared
        private readonly SyncVar<bool> _ready = new SyncVar<bool>();

        /// <summary>The name to show; empty until the owner sent it.</summary>
        public string PlayerName => _name.Value;

        /// <summary>A number for players without a name (1 for the host).</summary>
        public int Number => OwnerId + 1;

        public int HomeIndex => _home.Value;
        public bool Ready => _ready.Value;

        /// <summary>The host's own player (always ready: it launches).</summary>
        public bool IsHostPlayer() => Owner != null && Owner.IsHost;

        public override void OnStartNetwork()
        {
            base.OnStartNetwork();
            _home.OnChange += OnHomeChanged;
        }

        public override void OnStopNetwork()
        {
            base.OnStopNetwork();
            _home.OnChange -= OnHomeChanged;
        }

        public override void OnStartServer()
        {
            base.OnStartServer();
            if (MatchDirector.Current != null) MatchDirector.Current.AuthorityAdmit(this);
        }

        public override void OnStartClient()
        {
            base.OnStartClient();
            GetComponent<PlayerRigToggle>().SetLocal(IsOwner);
            ApplyHome();
            if (IsOwner) SetNameRpc(SteamSession.Ready ? Steamworks.SteamFriends.GetPersonaName() : string.Empty);
        }

        public override void OnStopClient()
        {
            base.OnStopClient();
            if (IsOwner) LocalPlayer.Clear(gameObject);
        }

        // ---- Host ----

        /// <summary>Host: this player's base is now this spawn point; optionally sent there at once.</summary>
        public void AuthoritySetHome(int index, bool teleport)
        {
            if (!IsServerInitialized) return;
            _home.Value = index;
            ApplyHome();
            if (!teleport) return;
            SpawnPoint[] spawns = SpawnPoint.Sorted();
            if (index < 0 || index >= spawns.Length) return;
            Transform t = spawns[index].transform;
            GetComponent<PlayerMotor>().Teleport(t.position, Quaternion.Euler(0f, t.eulerAngles.y, 0f));
        }

        public void AuthoritySetReady(bool ready)
        {
            if (IsServerInitialized) _ready.Value = ready;
        }

        // ---- Requests from the owner ----

        public void RequestSwitchTeam() => SwitchTeamRpc();
        public void RequestReady(bool ready) => ReadyRpc(ready);

        [ServerRpc]
        private void SwitchTeamRpc()
        {
            if (MatchDirector.Current != null) MatchDirector.Current.AuthoritySwitchTeam(this);
        }

        [ServerRpc]
        private void ReadyRpc(bool ready)
        {
            if (MatchDirector.Current != null && MatchDirector.Current.InLobby) _ready.Value = ready;
        }

        [ServerRpc]
        private void SetNameRpc(string playerName)
        {
            var clean = new System.Text.StringBuilder();
            foreach (char c in playerName ?? string.Empty)
                if (!char.IsControl(c)) clean.Append(c); // the results are sent as lines of text
            playerName = clean.ToString().Trim();
            if (playerName.Length > MaxNameLength) playerName = playerName.Substring(0, MaxNameLength);
            _name.Value = playerName;
        }

        // ---- Every machine ----

        private void OnHomeChanged(int previous, int next, bool asServer)
        {
            ApplyHome();
            // The host moved the body to the other base; only the owner can turn its own view.
            Transform home = GetComponent<PlayerMotor>().Home;
            if (IsOwner && home != null && TryGetComponent(out PlayerLook look)) look.Face(home.eulerAngles.y);
        }

        private void ApplyHome()
        {
            int index = _home.Value;
            SpawnPoint[] spawns = SpawnPoint.Sorted();
            if (index >= 0 && index < spawns.Length) GetComponent<PlayerMotor>().SetHome(spawns[index]);
        }
    }
}
