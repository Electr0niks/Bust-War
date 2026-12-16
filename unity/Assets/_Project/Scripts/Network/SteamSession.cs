using Steamworks;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace BustWars.Game.Network
{
    /// <summary>
    /// M2 step 4: starts Steam for the game (App ID 480 "Spacewar" during development, read from
    /// steam_appid.txt next to the project or the executable). If Steam is not running, the game still works
    /// on the local network: Steam features are simply unavailable (no error, it is a normal situation).
    /// </summary>
    [DefaultExecutionOrder(-995)] // before Localizer, which asks for Steam's language; OnApplicationQuit still closes the network itself before shutting Steam down
    [NoAutoStaticsCleanup] // Ready is reset by ResetStatics below.
    public sealed class SteamSession : MonoBehaviour
    {
        /// <summary>True once Steam answered: lobbies, invitations and the Steam transport can be used.</summary>
        public static bool Ready { get; private set; }

        /// <summary>Language of the Steam client ("french", "english"...); empty without Steam.</summary>
        public static string Language => Ready ? SteamUtils.GetSteamUILanguage() : string.Empty;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => Ready = false;

        private void Awake()
        {
            if (Ready) return; // a scene reload keeps the first session
            if (!Packsize.Test()) Debug.LogError("SteamSession: Steamworks.NET was built for another platform (Packsize).", this);
            if (!DllCheck.Test()) Debug.LogError("SteamSession: wrong steam_api64.dll version (DllCheck).", this);
            try
            {
                Ready = SteamAPI.Init();
            }
            catch (System.DllNotFoundException e)
            {
                Debug.LogError("SteamSession: steam_api64.dll not found. " + e.Message, this);
                Ready = false;
            }
            Debug.Log(Ready
                ? "Steam ready."
                : "Steam is not running: local network only.");
        }

        private void Update()
        {
            if (Ready) SteamAPI.RunCallbacks();
        }

        private void OnApplicationQuit()
        {
            if (!Ready) return;
            // Close the network and the Steam transport first: their sockets call Steam while closing.
            if (FishNet.Managing.NetworkManager.Instances.Count > 0)
            {
                var nm = FishNet.Managing.NetworkManager.Instances[0];
                if (nm.ClientManager.Started) nm.ClientManager.StopConnection();
                if (nm.ServerManager.Started) nm.ServerManager.StopConnection(true);
            }
            foreach (var transport in FindObjectsByType<FishySteamworks.FishySteamworks>()) transport.Shutdown();
            foreach (var lobby in FindObjectsByType<SteamLobby>()) lobby.Leave();
            SteamAPI.Shutdown();
            Ready = false;
        }
    }
}
