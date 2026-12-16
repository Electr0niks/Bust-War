using BustWars.Game.UI;
using FishNet.Managing;
using FishNet.Transporting;
using FishNet.Transporting.Multipass;
using FishNet.Transporting.Tugboat;
using UnityEngine;
using UnityEngine.UI;

namespace BustWars.Game.Network
{
    /// <summary>
    /// M2: host or join a game. The host always listens on the local network (Tugboat) and, when Steam runs,
    /// also through the Steam relay with a friends-only lobby to invite friends (FishySteamworks). Joining by
    /// address uses the local network; accepting a Steam invite joins through Steam automatically.
    /// Command line for tests: "-bwhost", "-bwjoin 127.0.0.1", "-bwlatency 100".
    /// </summary>
    public sealed class ConnectionMenu : MonoBehaviour
    {
        [SerializeField] private NetworkManager network;
        [SerializeField] private Multipass multipass;
        [SerializeField] private Tugboat local;
        [SerializeField] private FishySteamworks.FishySteamworks steam;
        [SerializeField] private SteamLobby lobby;
        [SerializeField] private string defaultAddress = "127.0.0.1";

        private GameObject _panel;
        private InputField _address;
        private Text _status;
        private Text _steamLabel;
        private GameObject _inviteButton;
        private Selectable[] _panelControls = new Selectable[0];
        private bool _connecting;

        /// <summary>Starts a server and its own client (the host plays too).</summary>
        public void Host()
        {
            if (!BeginConnecting()) return;
            multipass.StartConnection(true, IndexOf(local));
            // Advertise a lobby only if the Steam relay really listens, or invited friends would reach nobody.
            if (SteamSession.Ready && multipass.StartConnection(true, IndexOf(steam))) lobby.CreateLobby();
            else if (SteamSession.Ready) _steamLabel.text = Localizer.Get("net.lobbyFailed");
            multipass.SetClientTransport(local); // the host's own player joins locally
            network.ClientManager.StartConnection();
            SetStatus("net.connecting");
        }

        /// <summary>"Entraînement": a hosted session without clock or opponent (friends can still join).</summary>
        public void Training()
        {
            if (_connecting) return;
            Match.MatchDirector.TrainingRequested = true;
            Host();
        }

        /// <summary>Joins a host on the local network by address.</summary>
        public void Join(string address)
        {
            if (!BeginConnecting()) return;
            multipass.SetClientTransport(local);
            local.SetClientAddress(string.IsNullOrWhiteSpace(address) ? defaultAddress : address.Trim());
            network.ClientManager.StartConnection();
            SetStatus("net.connecting");
        }

        /// <summary>Joins a friend's game through Steam (host SteamID from the lobby).</summary>
        public void JoinSteam(string hostSteamId)
        {
            // An invite accepted during a game: one game at a time.
            if (_connecting || network.ClientManager.Started || network.ServerManager.Started)
            {
                _steamLabel.text = Localizer.Get("net.leaveFirst");
                return;
            }
            BeginConnecting();
            multipass.SetClientTransport(steam);
            steam.SetClientAddress(hostSteamId);
            network.ClientManager.StartConnection();
            SetStatus("net.joiningFriend");
        }

        // One connection attempt at a time: the buttons stay off until it succeeds or stops.
        private bool BeginConnecting()
        {
            if (_connecting) return false;
            _connecting = true;
            foreach (Selectable s in _panelControls) s.interactable = false;
            return true;
        }

        private void EndConnecting()
        {
            _connecting = false;
            foreach (Selectable s in _panelControls) s.interactable = true;
        }

        private int IndexOf(Transport transport)
        {
            for (int i = 0; i < multipass.Transports.Count; i++)
                if (multipass.Transports[i] == transport) return i;
            return 0;
        }

        private void Start()
        {
            if (network == null || multipass == null || local == null || steam == null || lobby == null)
            {
                Debug.LogError("ConnectionMenu: drag the NetworkManager, its transports and the SteamLobby into the fields.", this);
                enabled = false;
                return;
            }
            BuildUi();
            network.ClientManager.OnClientConnectionState += OnClientState;
            lobby.LobbyReady += OnLobbyReady;
            lobby.JoinHost += JoinSteam;
            lobby.Failed += OnLobbyFailed;

            string[] args = System.Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length; i++)
            {
                // Test only: "-bwlatency 100" simulates that many milliseconds of latency (GDD: fluid at 100 ms).
                if (args[i] == "-bwlatency" && i + 1 < args.Length && long.TryParse(args[i + 1], out long ms))
                {
                    network.TransportManager.LatencySimulator.SetEnabled(true);
                    network.TransportManager.LatencySimulator.SetLatency(ms);
                }
            }
            for (int i = 0; i < args.Length; i++)
            {
                if (args[i] == "-bwhost") Host();
                else if (args[i] == "-bwtraining") Training();
                else if (args[i] == "-bwjoin") Join(i + 1 < args.Length ? args[i + 1] : defaultAddress);
            }
        }

        private void OnDestroy()
        {
            if (network != null) network.ClientManager.OnClientConnectionState -= OnClientState;
            if (lobby == null) return;
            lobby.LobbyReady -= OnLobbyReady;
            lobby.JoinHost -= JoinSteam;
            lobby.Failed -= OnLobbyFailed;
        }

        private void OnClientState(ClientConnectionStateArgs args)
        {
            bool connected = args.ConnectionState == LocalConnectionState.Started;
            _panel.SetActive(!connected);
            if (args.ConnectionState == LocalConnectionState.Started) _connecting = false;
            if (args.ConnectionState == LocalConnectionState.Stopped)
            {
                EndConnecting();
                if (Match.MatchDirector.Current != null) Match.MatchDirector.Current.ResetForNewSession();
                Match.MatchDirector.TrainingRequested = false; // the next session is a normal one unless asked again
                SetStatus("net.disconnected");
                lobby.Leave();
                _inviteButton.SetActive(false);
            }
            if (!connected)
            {
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;
            }
        }

        private void OnLobbyReady()
        {
            _inviteButton.SetActive(true);
            _steamLabel.text = Localizer.Get("net.steamLobbyReady");
        }

        private void SetStatus(string key) => _status.text = Localizer.Get(key);

        // Shown at the top right: the menu panel is hidden while a game runs.
        private void OnLobbyFailed(string key)
        {
            _steamLabel.text = Localizer.Get(key);
            if (!network.ClientManager.Started) SetStatus(key);
        }

        private void BuildUi()
        {
            Canvas canvas = UiFactory.CreateCanvas(transform, "ConnectionCanvas", 40);
            canvas.gameObject.AddComponent<GraphicRaycaster>();
            var center = new Vector2(0.5f, 0.5f);
            _panel = UiFactory.Image(canvas.transform, "Panel", center, Vector2.zero, new Vector2(520f, 470f),
                new Color(0f, 0f, 0f, 0.7f)).gameObject;

            Text title = UiFactory.Text(_panel.transform, "Title", center, new Vector2(0f, 190f), new Vector2(480f, 40f), 30);
            title.text = Localizer.Get("menu.play");
            Text game = UiFactory.Text(_panel.transform, "GameTitle", center, new Vector2(0f, 350f), new Vector2(1200f, 150f), 120);
            game.text = Localizer.Get("game.title");
            game.fontStyle = FontStyle.Bold;
            game.color = new Color(1f, 0.85f, 0.3f);

            Button host = UiFactory.Button(_panel.transform, "Host", center, new Vector2(0f, 130f), new Vector2(300f, 48f),
                Localizer.Get("net.host"));
            host.onClick.AddListener(Host);
            Button training = UiFactory.Button(_panel.transform, "Training", center, new Vector2(0f, 72f), new Vector2(300f, 48f),
                Localizer.Get("menu.training"));
            training.onClick.AddListener(Training);

            _address = UiFactory.InputField(_panel.transform, "Address", center, new Vector2(-75f, 12f), new Vector2(220f, 44f),
                defaultAddress, Localizer.Get("net.address"));
            Button join = UiFactory.Button(_panel.transform, "Join", center, new Vector2(115f, 12f), new Vector2(140f, 44f),
                Localizer.Get("net.join"));
            join.onClick.AddListener(() => Join(_address.text));

            Button settings = UiFactory.Button(_panel.transform, "Settings", center, new Vector2(0f, -50f), new Vector2(300f, 48f),
                Localizer.Get("menu.settings"));
            settings.onClick.AddListener(() => { if (SettingsView.Instance != null) SettingsView.Instance.Open(); });
            Button quit = UiFactory.Button(_panel.transform, "Quit", center, new Vector2(0f, -108f), new Vector2(300f, 48f),
                Localizer.Get("menu.quit"));
            quit.onClick.AddListener(Application.Quit);

            _panelControls = new Selectable[] { host, training, _address, join, settings, quit };
            _status = UiFactory.Text(_panel.transform, "Status", center, new Vector2(0f, -180f), new Vector2(480f, 30f), 20);
            _status.text = string.Empty;

            // Steam state, top right, and the invite button once the lobby exists (Escape frees the mouse to click).
            var topRight = new Vector2(1f, 1f);
            _steamLabel = UiFactory.Text(canvas.transform, "SteamState", topRight, new Vector2(-220f, -30f), new Vector2(420f, 26f), 20,
                TextAnchor.MiddleRight);
            _steamLabel.text = Localizer.Get(SteamSession.Ready ? "net.steamReady" : "net.steamUnavailable");
            Button invite = UiFactory.Button(canvas.transform, "Invite", topRight, new Vector2(-130f, -70f), new Vector2(220f, 40f),
                Localizer.Get("lobby.inviteFriends"));
            invite.onClick.AddListener(lobby.InviteFriends);
            _inviteButton = invite.gameObject;
            _inviteButton.SetActive(false);
        }
    }
}
