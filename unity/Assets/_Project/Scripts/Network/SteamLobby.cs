using System;
using System.Collections.Generic;
using Steamworks;
using UnityEngine;

namespace BustWars.Game.Network
{
    /// <summary>A friend connected to Steam, for the invitation list.</summary>
    public readonly struct SteamFriend
    {
        public SteamFriend(ulong id, string name, bool inThisGame)
        {
            Id = id;
            Name = name;
            InThisGame = inThisGame;
        }

        public ulong Id { get; }
        public string Name { get; }
        public bool InThisGame { get; }
    }

    /// <summary>
    /// M2 step 4: private Steam lobby (GDD: invite friends, no public matchmaking). The host creates a
    /// friends-only lobby (network.maxPlayers, 3v3 at most) and stores its SteamID in it; friends join from the invite or the Steam friends list
    /// ("Join game"), read the host's SteamID and connect through the Steam relay (FishySteamworks).
    /// </summary>
    public sealed class SteamLobby : MonoBehaviour
    {
        private const string HostKey = "bw_host";

        private CallResult<LobbyCreated_t> _created;
        private Callback<GameLobbyJoinRequested_t> _joinRequested;
        private Callback<LobbyEnter_t> _entered;
        private Callback<LobbyInvite_t> _invited;
        private CSteamID _lobby = CSteamID.Nil;
        private CSteamID _invitedTo = CSteamID.Nil;
        private bool _hosting;

        /// <summary>Host: the lobby exists, friends can be invited.</summary>
        public event Action LobbyReady;
        /// <summary>Joining a friend: connect to this host SteamID (as text, for the transport).</summary>
        public event Action<string> JoinHost;
        /// <summary>Something failed, with the text key of the reason.</summary>
        public event Action<string> Failed;
        /// <summary>A friend invites this player, with the friend's name.</summary>
        public event Action<string> Invited;

        public bool HasLobby => _lobby != CSteamID.Nil;

        private void Start()
        {
            if (!SteamSession.Ready) return;
            EnsureCallbacks();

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
            EnsureCallbacks(); // hosting from the command line can come before our Start
            _hosting = true;
            int maxPlayers = BustWars.Game.Config.BalanceLoader.Current?.network.maxPlayers ?? 6;
            _created.Set(SteamMatchmaking.CreateLobby(ELobbyType.k_ELobbyTypeFriendsOnly, maxPlayers));
        }

        private void EnsureCallbacks()
        {
            if (_created != null) return;
            _created = CallResult<LobbyCreated_t>.Create(OnLobbyCreated);
            _joinRequested = Callback<GameLobbyJoinRequested_t>.Create(OnJoinRequested);
            _entered = Callback<LobbyEnter_t>.Create(OnLobbyEntered);
            _invited = Callback<LobbyInvite_t>.Create(OnInvited);
        }

        /// <summary>Friends connected right now: those already in this game first, then by name.</summary>
        public static List<SteamFriend> OnlineFriends()
        {
            var friends = new List<SteamFriend>();
            if (!SteamSession.Ready) return friends;
            int n = SteamFriends.GetFriendCount(EFriendFlags.k_EFriendFlagImmediate);
            for (int i = 0; i < n; i++)
            {
                CSteamID id = SteamFriends.GetFriendByIndex(i, EFriendFlags.k_EFriendFlagImmediate);
                if (SteamFriends.GetFriendPersonaState(id) == EPersonaState.k_EPersonaStateOffline) continue;
                bool here = SteamFriends.GetFriendGamePlayed(id, out FriendGameInfo_t game) && game.m_gameID.AppID() == SteamUtils.GetAppID();
                friends.Add(new SteamFriend(id.m_SteamID, SteamFriends.GetFriendPersonaName(id), here));
            }
            friends.Sort((a, b) => a.InThisGame != b.InThisGame ? (a.InThisGame ? -1 : 1)
                : string.Compare(a.Name, b.Name, StringComparison.CurrentCultureIgnoreCase));
            return friends;
        }

        /// <summary>Host: invites this friend to the lobby. They get it in their game and in their Steam chat.</summary>
        public bool Invite(ulong friendId) => HasLobby && SteamSession.Ready && SteamMatchmaking.InviteUserToLobby(_lobby, new CSteamID(friendId));

        /// <summary>Joins the lobby of the last invitation received.</summary>
        public void AcceptInvite()
        {
            if (_invitedTo != CSteamID.Nil && SteamSession.Ready) SteamMatchmaking.JoinLobby(_invitedTo);
            _invitedTo = CSteamID.Nil;
        }

        private void OnInvited(LobbyInvite_t invite)
        {
            if (HasLobby || new CGameID(invite.m_ulGameID).AppID() != SteamUtils.GetAppID()) return;
            _invitedTo = new CSteamID(invite.m_ulSteamIDLobby);
            Invited?.Invoke(SteamFriends.GetFriendPersonaName(new CSteamID(invite.m_ulSteamIDUser)));
        }

        public void Leave()
        {
            if (!HasLobby) return;
            if (SteamSession.Ready) SteamMatchmaking.LeaveLobby(_lobby); // after quitting, Steam drops it itself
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
            if (_hosting) { _lobby = new CSteamID(entered.m_ulSteamIDLobby); return; } // the host enters its own lobby too
            // Full, closed or forbidden lobby: say so instead of connecting to nobody.
            if (entered.m_EChatRoomEnterResponse != (uint)EChatRoomEnterResponse.k_EChatRoomEnterResponseSuccess)
            {
                Failed?.Invoke("net.lobbyFailed");
                return;
            }
            _lobby = new CSteamID(entered.m_ulSteamIDLobby);
            string host = SteamMatchmaking.GetLobbyData(_lobby, HostKey);
            if (string.IsNullOrEmpty(host)) host = SteamMatchmaking.GetLobbyOwner(_lobby).m_SteamID.ToString();
            if (!ulong.TryParse(host, out ulong id) || id == 0)
            {
                Leave();
                Failed?.Invoke("net.lobbyFailed");
                return;
            }
            JoinHost?.Invoke(host);
        }
    }
}
