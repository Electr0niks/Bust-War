using BustWars.Game.UI;
using FishNet.Managing;
using FishNet.Transporting;
using UnityEngine;
using UnityEngine.UI;

namespace BustWars.Game.Network
{
    /// <summary>
    /// M2 step 1: host or join a game on the local network (FishNet Tugboat transport), before the Steam
    /// lobby. Hidden once connected; comes back if the connection is lost.
    /// Command line for tests: "-bwhost" hosts at once, "-bwjoin 127.0.0.1" joins at once,
    /// "-bwlatency 100" adds simulated latency.
    /// </summary>
    public sealed class ConnectionMenu : MonoBehaviour
    {
        [SerializeField] private NetworkManager network;
        [SerializeField] private string defaultAddress = "127.0.0.1";

        private GameObject _panel;
        private InputField _address;
        private Text _status;

        /// <summary>Starts a server and its own client (the host plays too).</summary>
        public void Host()
        {
            network.ServerManager.StartConnection();
            network.ClientManager.StartConnection();
            SetStatus("net.connecting");
        }

        public void Join(string address)
        {
            network.TransportManager.Transport.SetClientAddress(string.IsNullOrWhiteSpace(address) ? defaultAddress : address.Trim());
            network.ClientManager.StartConnection();
            SetStatus("net.connecting");
        }

        private void Start()
        {
            if (network == null)
            {
                Debug.LogError("ConnectionMenu: drag the NetworkManager into the field.", this);
                enabled = false;
                return;
            }
            BuildUi();
            network.ClientManager.OnClientConnectionState += OnClientState;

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
                else if (args[i] == "-bwjoin") Join(i + 1 < args.Length ? args[i + 1] : defaultAddress);
            }
        }

        private void OnDestroy()
        {
            if (network != null) network.ClientManager.OnClientConnectionState -= OnClientState;
        }

        private void OnClientState(ClientConnectionStateArgs args)
        {
            bool connected = args.ConnectionState == LocalConnectionState.Started;
            _panel.SetActive(!connected);
            if (args.ConnectionState == LocalConnectionState.Stopped) SetStatus("net.disconnected");
            if (!connected)
            {
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;
            }
        }

        private void SetStatus(string key) => _status.text = Localizer.Get(key);

        private void BuildUi()
        {
            Canvas canvas = UiFactory.CreateCanvas(transform, "ConnectionCanvas", 40);
            canvas.gameObject.AddComponent<GraphicRaycaster>();
            var center = new Vector2(0.5f, 0.5f);
            _panel = UiFactory.Image(canvas.transform, "Panel", center, Vector2.zero, new Vector2(520f, 300f),
                new Color(0f, 0f, 0f, 0.7f)).gameObject;

            Text title = UiFactory.Text(_panel.transform, "Title", center, new Vector2(0f, 110f), new Vector2(480f, 40f), 30);
            title.text = Localizer.Get("menu.play");

            Button host = UiFactory.Button(_panel.transform, "Host", center, new Vector2(0f, 50f), new Vector2(300f, 48f),
                Localizer.Get("net.host"));
            host.onClick.AddListener(Host);

            _address = UiFactory.InputField(_panel.transform, "Address", center, new Vector2(-75f, -20f), new Vector2(220f, 44f),
                defaultAddress, Localizer.Get("net.address"));
            Button join = UiFactory.Button(_panel.transform, "Join", center, new Vector2(115f, -20f), new Vector2(140f, 44f),
                Localizer.Get("net.join"));
            join.onClick.AddListener(() => Join(_address.text));

            _status = UiFactory.Text(_panel.transform, "Status", center, new Vector2(0f, -100f), new Vector2(480f, 30f), 20);
            _status.text = string.Empty;
        }
    }
}
