using System.Collections.Generic;
using BustWars.Core.Match;
using BustWars.Game.Audio;
using BustWars.Game.Match;
using BustWars.Game.Network;
using BustWars.Game.Player;
using UnityEngine;
using UnityEngine.UI;

namespace BustWars.Game.UI
{
    /// <summary>
    /// M5: the lobby (docs/UI.md), shown online before the match and after "Retour au lobby". Two columns,
    /// blue and orange; the host picks the format and launches; the others switch team and say they are ready.
    /// Controls stay off meanwhile.
    /// </summary>
    public sealed class LobbyView : MonoBehaviour
    {
        [Tooltip("Seconds between two refreshes of the player list.")]
        [SerializeField] private float refreshEverySec = 0.1f;

        [SerializeField] private Color blue = new Color(0.35f, 0.6f, 1f);
        [SerializeField] private Color orange = new Color(1f, 0.55f, 0.2f);
        [SerializeField] private Color readyColor = new Color(0.45f, 0.9f, 0.45f);

        private GameObject _panel;
        private readonly List<Text> _blueRows = new List<Text>();
        private readonly List<Text> _orangeRows = new List<Text>();
        private readonly List<Button> _formats = new List<Button>();
        private Text _formatLabel;
        private Button _switch;
        private Button _ready;
        private Text _readyLabel;
        private Button _launch;
        private Text _status;
        private bool _wasInLobby;
        private int _rows;
        private float _nextRefresh;

        private void Start()
        {
            _rows = Config.BalanceLoader.Current != null ? Config.BalanceLoader.Current.match.maxTeamSize : 3;
            Canvas canvas = UiFactory.CreateCanvas(transform, "LobbyCanvas", 35);
            _panel = new GameObject("Lobby", typeof(RectTransform));
            _panel.transform.SetParent(canvas.transform, false);
            var centre = new Vector2(0.5f, 0.5f);
            UiFactory.Image(_panel.transform, "Dim", centre, Vector2.zero, new Vector2(4000f, 3000f), new Color(0f, 0f, 0f, 0.55f));
            Text title = UiFactory.Text(_panel.transform, "Title", centre, new Vector2(0f, 250f), new Vector2(800f, 80f), 64);
            title.text = Localizer.Get("lobby.title");

            Column("lobby.teamBlue", -260f, blue, _blueRows);
            Column("lobby.teamOrange", 260f, orange, _orangeRows);

            _formatLabel = UiFactory.Text(_panel.transform, "Format", centre, new Vector2(0f, -40f), new Vector2(600f, 36f), 24);
            for (int size = 1; size <= 3; size++)
            {
                int s = size;
                string label = Localizer.Table != null ? Localizer.Table.Format("lobby.formatOption", s) : Localizer.Get("lobby.formatOption");
                Button b = UiFactory.Button(_panel.transform, "Format_" + s, centre, new Vector2((s - 2) * 130f, -85f), new Vector2(110f, 44f), label);
                b.onClick.AddListener(() => OnFormat(s));
                _formats.Add(b);
            }

            _switch = UiFactory.Button(_panel.transform, "Switch", centre, new Vector2(-180f, -160f), new Vector2(320f, 52f), Localizer.Get("lobby.switchTeam"));
            _switch.onClick.AddListener(OnSwitch);
            _ready = UiFactory.Button(_panel.transform, "Ready", centre, new Vector2(180f, -160f), new Vector2(320f, 52f), Localizer.Get("lobby.ready"));
            _readyLabel = _ready.GetComponentInChildren<Text>();
            _ready.onClick.AddListener(OnReady);
            _launch = UiFactory.Button(_panel.transform, "Launch", centre, new Vector2(180f, -160f), new Vector2(320f, 52f), Localizer.Get("lobby.start"));
            _launch.onClick.AddListener(OnLaunch);
            _status = UiFactory.Text(_panel.transform, "Status", centre, new Vector2(0f, -225f), new Vector2(900f, 36f), 22);
            _panel.SetActive(false);
        }

        private void Column(string titleKey, float x, Color color, List<Text> rows)
        {
            var centre = new Vector2(0.5f, 0.5f);
            Text head = UiFactory.Text(_panel.transform, titleKey, centre, new Vector2(x, 170f), new Vector2(460f, 44f), 34);
            head.text = Localizer.Get(titleKey);
            head.color = color;
            Team team = rows == _blueRows ? Team.Blue : Team.Orange;
            UiFactory.TeamSign(_panel.transform, team, centre, new Vector2(x - 195f, 170f), 34f, color);
            for (int i = 0; i < _rows; i++)
            {
                UiFactory.Image(_panel.transform, titleKey + "_Slot" + i, centre, new Vector2(x, 115f - i * 48f), new Vector2(440f, 42f), new Color(color.r, color.g, color.b, 0.18f));
                rows.Add(UiFactory.Text(_panel.transform, titleKey + "_Row" + i, centre, new Vector2(x, 115f - i * 48f), new Vector2(420f, 42f), 24));
            }
        }

        private void Update()
        {
            MatchDirector director = MatchDirector.Current;
            bool inLobby = director != null && director.InLobby;
            if (inLobby != _wasInLobby)
            {
                _wasInLobby = inLobby;
                _panel.SetActive(inLobby);
                SetLocked(inLobby);
                if (!inLobby && Net.IsOnline) // after a disconnection the menu keeps the cursor
                {
                    Cursor.lockState = CursorLockMode.Locked;
                    Cursor.visible = false;
                    SfxPlayer.Play2D(Sfx.Gong, 0.6f);
                }
            }
            if (!inLobby) return;
            SetLocked(true); // the local player may appear after the lobby opened
            if (Cursor.lockState != CursorLockMode.None || !Cursor.visible)
            {
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;
            }
            if (Time.unscaledTime < _nextRefresh) return;
            _nextRefresh = Time.unscaledTime + refreshEverySec;
            Refresh(director);
        }

        private void Refresh(MatchDirector director)
        {
            int blueCount = 0, orangeCount = 0;
            foreach (Text t in _blueRows) t.text = string.Empty;
            foreach (Text t in _orangeRows) t.text = string.Empty;
            NetworkPlayer me = null;
            foreach (NetworkPlayer p in MatchDirector.Players())
            {
                if (p.IsOwner) me = p;
                bool isBlue = p.GetComponent<PlayerMotor>().Team == Team.Blue;
                List<Text> rows = isBlue ? _blueRows : _orangeRows;
                int index = isBlue ? blueCount++ : orangeCount++;
                if (index >= rows.Count) continue;
                string name = PlayerNames.Of(p.GetComponent<Combat.PlayerVitals>());
                rows[index].text = p.Ready && Localizer.Table != null ? Localizer.Table.Format("lobby.readyMark", name) : name;
                rows[index].color = p.Ready ? readyColor : Color.white;
            }

            bool host = Net.HasAuthority;
            int size = director.TeamSize;
            _formatLabel.text = Localizer.Get("lobby.format");
            for (int i = 0; i < _formats.Count; i++)
            {
                _formats[i].interactable = host;
                _formats[i].targetGraphic.color = i + 1 == size ? new Color(1f, 0.85f, 0.3f, 0.95f) : new Color(0.6f, 0.6f, 0.6f, 0.7f);
            }
            _switch.interactable = me != null;
            _ready.gameObject.SetActive(!host);
            _launch.gameObject.SetActive(host);
            if (me != null) _readyLabel.text = Localizer.Get(me.Ready ? "lobby.notReady" : "lobby.ready");

            LaunchCheck check = director.LaunchStatus();
            _launch.interactable = check == LaunchCheck.Ok;
            _status.text = check == LaunchCheck.Ok
                ? Localizer.Get(host ? "lobby.why.Ok" : "lobby.waitHost")
                : Localizer.Get("lobby.why." + check);
        }

        private void OnFormat(int size)
        {
            SfxPlayer.Play2D(Sfx.ShopOpen, 0.5f);
            MatchDirector.Current?.AuthoritySetTeamSize(size);
        }

        private void OnSwitch()
        {
            SfxPlayer.Play2D(Sfx.ShopOpen, 0.5f);
            Mine()?.RequestSwitchTeam();
        }

        private void OnReady()
        {
            NetworkPlayer me = Mine();
            if (me == null) return;
            SfxPlayer.Play2D(me.Ready ? Sfx.ShopOpen : Sfx.Coin, 0.6f);
            me.RequestReady(!me.Ready);
        }

        private void OnLaunch()
        {
            MatchDirector.Current?.AuthorityLaunch();
        }

        private static NetworkPlayer Mine() =>
            LocalPlayer.Root != null ? LocalPlayer.Root.GetComponent<NetworkPlayer>() : null;

        private static void SetLocked(bool locked)
        {
            if (LocalPlayer.Root != null && LocalPlayer.Root.TryGetComponent(out PlayerInputReader input)) input.Locked = locked;
        }
    }
}
