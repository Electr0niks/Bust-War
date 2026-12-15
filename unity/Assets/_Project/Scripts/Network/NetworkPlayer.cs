using FishNet.Object;
using FishNet.Object.Synchronizing;
using UnityEngine;

namespace BustWars.Game.Network
{
    /// <summary>
    /// M2: one per connected player. The owner's machine controls it (client-authoritative movement,
    /// synced by NetworkTransform); every other machine only sees its body.
    /// M5: also the player's name (Steam name, or "Joueur N" without Steam) for the results screen.
    /// </summary>
    [RequireComponent(typeof(PlayerRigToggle))]
    public sealed class NetworkPlayer : NetworkBehaviour
    {
        private const int MaxNameLength = 24;

        private readonly SyncVar<string> _name = new SyncVar<string>(string.Empty);

        /// <summary>The name to show; empty until the owner sent it.</summary>
        public string PlayerName => _name.Value;

        /// <summary>A number for players without a name (1 for the host).</summary>
        public int Number => OwnerId + 1;

        public override void OnStartClient()
        {
            base.OnStartClient();
            GetComponent<PlayerRigToggle>().SetLocal(IsOwner);
            if (IsOwner) SetNameRpc(SteamSession.Ready ? Steamworks.SteamFriends.GetPersonaName() : string.Empty);
        }

        public override void OnStopClient()
        {
            base.OnStopClient();
            if (IsOwner) LocalPlayer.Clear(gameObject);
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
    }
}
