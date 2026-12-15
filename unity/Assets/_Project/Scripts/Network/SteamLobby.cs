using System;
using Steamworks;
using UnityEngine;

namespace BustWars.Game.Network
{
    /// <summary>
    /// M2 step 4: private Steam lobby (GDD: invite friends, no public matchmaking). The host creates a
    /// friends-only lobby and stores its SteamID in it; friends join from the invite or the Steam friends list
    /// ("Join game"), read the host's SteamID and connect through the Steam relay (FishySteamworks).
    /// </summary>
    public sealed class SteamLobby : MonoBehaviour
    {
        private const string HostKey = "bw_host";
        [SerializeField] private int maxPlayers = 4; // 2v2 standard (GDD)

        private CallResult<LobbyCreated_t> _created;
        private Callback<GameLobbyJoinRequested_t> _joinRequested;
        private Callback<LobbyEnter_t> _entered;
        private CSteamID _lobby = CSteamID.Nil;
        private bool _hosting;

        /// <summary>Host: the lobby exists, friends can be invited.</summary>
        public event Action LobbyReady;
        /// <summary>Joining a friend: connect to this host SteamID (as text, for the transport).</summary>
        public event Action<string> JoinHost;
        /// <summary>Something failed, with the text key of the reason.</summary>
        public event Action<string> Failed;

        public bool HasLobby => _lobby != CSteamID.Nil;

        private void Start()
        {
            if (!SteamSession.Ready) return;
            _created = CallResult<LobbyCreated_t>.Create(OnLobbyCreated);
            _joinRequested = Callback<GameLobbyJoinRequested_t>.Create(OnJoinRequested);
            _entered = Callback<LobbyEnter_t>.Create(OnLobbyEntered);

            // Started from the Steam friends list ("Join game") while the game was closed: +connect_lobby <id>.
            string[] args = Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length - 1; i++)
                if (args[i] == "+connect_lobby" && ulong.TryParse(args[i + 1], out ulong id))
                    SteamMatchmaking.JoinLobby(new CSteamID(id));
        }

        /// <summary>Host: creates the friends-only lobby.</summary>
        public void CreateLobby()
        {
            if (!SteamSession.Ready) { Failed?.Invoke("net.steamUnavailable"); return; }
            _hosting = true;
            _created.Set(SteamMatchmaking.CreateLobby(ELobbyType.k_ELobbyTypeFriendsOnly, maxPlayers));
        }

        /// <summary>Host: opens the Steam overlay to invite friends to the lobby.</summary>
        public void InviteFriends()
        {
            if (HasLobby) SteamFriends.ActivateGameOverlayInviteDialog(_lobby);
        }

        public void Leave()
        {
            if (!HasLobby) return;
            SteamMatchmaking.LeaveLobby(_lobby);
            _lobby = CSteamID.Nil;
            _hosting = false;
        }

        private void OnDestroy() => Leave();

        private void OnLobbyCreated(LobbyCreated_t result, bool ioFailure)
        {
            if (ioFailure || result.m_eResult != EResult.k_EResultOK)
            {
                _hosting = false;
                Failed?.Invoke("net.lobbyFailed");
                return;
            }
            _lobby = new CSteamID(result.m_ulSteamIDLobby);
            SteamMatchmaking.SetLobbyData(_lobby, HostKey, SteamUser.GetSteamID().m_SteamID.ToString());
            LobbyReady?.Invoke();
        }

        private void OnJoinRequested(GameLobbyJoinRequested_t request) => SteamMatchmaking.JoinLobby(request.m_steamIDLobby);

        private void OnLobbyEntered(LobbyEnter_t entered)
        {
            _lobby = new CSteamID(entered.m_ulSteamIDLobby);
            if (_hosting) return; // the host enters its own lobby too
            string host = SteamMatchmaking.GetLobbyData(_lobby, HostKey);
            if (string.IsNullOrEmpty(host)) host = SteamMatchmaking.GetLobbyOwner(_lobby).m_SteamID.ToString();
            JoinHost?.Invoke(host);
        }
    }
}
