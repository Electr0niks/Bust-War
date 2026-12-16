using System.Collections.Generic;
using BustWars.Core.Match;
using BustWars.Game.Audio;
using BustWars.Game.Combat;
using BustWars.Game.Match;
using BustWars.Game.Network;
using BustWars.Game.Player;
using UnityEngine;
using UnityEngine.UI;

namespace BustWars.Game.UI
{
    /// <summary>
    /// M5: the end of the match (GDD section 3). Controls stop as soon as a bust falls; after the replay,
    /// "Victoire !" or "Défaite…", the winning team, then the titles one by one with a little jingle each
    /// (docs/AUDIO_VFX.md). The host chooses the rematch; the others wait for it.
    /// </summary>
    public sealed class ResultsView : MonoBehaviour
    {
        [SerializeField] private float firstTitleDelaySec = 1f;
        [SerializeField] private float titleEverySec = 0.8f;
        [SerializeField] private Color blue = UiStyle.Blue;
        [SerializeField] private Color orange = UiStyle.Orange;

        [Tooltip("Black bars over the game HUD while the fall is replayed.")]
        [SerializeField] private float barHeight = 140f;

        private const float SignSize = 38f;

        private GameObject _panel;
        private GameObject _replayBars;
        private Text _headline;
        private Text _winner;
        private readonly List<Text> _lines = new List<Text>();
        private Button _rematch;
        private Button _shuffle;
        private Button _lobby;
        private Text _waiting;
        private Image _sign;
        private Image _medal; // the winning Bustus
        private Image _face;
        private MatchDirector _director;
        private FallReplay _replay;
        private List<(EndTitle title, string player)> _titles = new List<(EndTitle, string)>();
        private float _shownAt = -1f;
        private int _revealed;

        private void Start()
        {
            Canvas canvas = UiFactory.CreateCanvas(transform, "ResultsCanvas", 40, clickable: true);
            _panel = new GameObject("Results", typeof(RectTransform));
            _panel.transform.SetParent(canvas.transform, false);
            var centre = new Vector2(0.5f, 0.5f);
            UiFactory.Image(_panel.transform, "Dim", centre, Vector2.zero, new Vector2(4000f, 3000f), UiStyle.Dim);
            _headline = UiFactory.Text(_panel.transform, "Headline", centre, new Vector2(0f, 225f), new Vector2(1400f, 170f), 140);
            UiFactory.AddOutline(_headline, 6f);
            _winner = UiFactory.Text(_panel.transform, "Winner", centre, new Vector2(0f, 135f), new Vector2(1000f, 44f), 34);
            UiFactory.AddOutline(_winner, 2f);
            _medal = UiFactory.Image(_panel.transform, "Medal", centre, new Vector2(0f, 395f), Vector2.one * 170f, blue, UiFactory.Disc);
            _face = UiFactory.Picture(_medal.transform, "Face", centre, Vector2.zero, 200f, null);
            UiFactory.Image(_medal.transform, "Badge", centre, new Vector2(68f, -58f), Vector2.one * 60f, UiStyle.Ink, UiFactory.Disc);
            _sign = UiFactory.TeamSign(_medal.transform, Team.Blue, centre, new Vector2(68f, -58f), SignSize, blue);
            for (int i = 0; i < 6; i++)
            {
                Text line = UiFactory.Pill(_panel.transform, "Title_" + i, centre, new Vector2(0f, 72f - i * 52f), 46f, 28);
                _lines.Add(line);
            }
            _rematch = UiFactory.Button(_panel.transform, "Rematch", centre, new Vector2(-410f, -290f), new Vector2(360f, 70f), Localizer.Get("results.rematch"));
            _rematch.onClick.AddListener(() => OnChoice(0));
            _shuffle = UiFactory.Button(_panel.transform, "RematchShuffle", centre, new Vector2(0f, -290f), new Vector2(430f, 70f), Localizer.Get("results.rematchShuffle"), UiStyle.Slate);
            _shuffle.onClick.AddListener(() => OnChoice(1));
            _lobby = UiFactory.Button(_panel.transform, "BackToLobby", centre, new Vector2(410f, -290f), new Vector2(360f, 70f), Localizer.Get("results.backToLobby"), UiStyle.Slate);
            _lobby.onClick.AddListener(() => OnChoice(2));
            _waiting = UiFactory.Text(_panel.transform, "Waiting", centre, new Vector2(0f, -290f), new Vector2(800f, 40f), 26);
            _waiting.text = Localizer.Get("results.waitHost");
            _panel.SetActive(false);

            _replayBars = new GameObject("ReplayBars", typeof(RectTransform));
            _replayBars.transform.SetParent(canvas.transform, false);
            var full = (RectTransform)_replayBars.transform; // the whole screen, so the bars sit at its edges
            full.anchorMin = Vector2.zero;
            full.anchorMax = Vector2.one;
            full.offsetMin = full.offsetMax = Vector2.zero;
            UiFactory.Image(_replayBars.transform, "Top", new Vector2(0.5f, 1f), new Vector2(0f, -barHeight * 0.5f), new Vector2(4000f, barHeight), Color.black);
            UiFactory.Image(_replayBars.transform, "Bottom", new Vector2(0.5f, 0f), new Vector2(0f, barHeight * 0.5f), new Vector2(4000f, barHeight), Color.black);
            Text label = UiFactory.Text(_replayBars.transform, "Label", new Vector2(0.5f, 0f), new Vector2(0f, barHeight * 0.5f), new Vector2(600f, 40f), 30);
            label.text = Localizer.Get("results.replay");
            label.color = UiStyle.Gold;
            _replayBars.SetActive(false);
        }

        private void OnDestroy()
        {
            if (_director != null)
            {
                _director.Ended -= OnEnded;
                _director.Restarted -= OnRestarted;
            }
            if (_replay != null) _replay.Finished -= Show;
        }

        private void Update()
        {
            if (_director == null)
            {
                _director = MatchDirector.Current;
                if (_director == null) return;
                _director.Ended += OnEnded;
                _director.Restarted += OnRestarted;
                _replay = _director.GetComponent<FallReplay>();
                if (_replay != null) _replay.Finished += Show;
                if (_director.Clock.IsOver) OnEnded(_director.Clock.Winner); // joined a finished match
            }
            bool replaying = _replay != null && _replay.Playing;
            if (_replayBars.activeSelf != replaying) _replayBars.SetActive(replaying);
            if (_shownAt < 0f) return;
            KeepCursorFree();
            // The titles appear one by one.
            if (_titles.Count == 0) _titles = _director.Results(); // a client may get them a moment later
            float since = Time.unscaledTime - _shownAt - firstTitleDelaySec;
            int due = since < 0f ? 0 : Mathf.Min(_titles.Count, 1 + Mathf.FloorToInt(since / titleEverySec));
            while (_revealed < due && _revealed < _lines.Count)
            {
                var (title, player) = _titles[_revealed];
                _lines[_revealed].text = Localizer.Table != null
                    ? Localizer.Table.Format("results.titleLine", Localizer.Get("title." + title), player)
                    : Localizer.Get("title." + title);
                _lines[_revealed].rectTransform.localScale = Vector3.one * 1.4f;
                SfxPlayer.Play2D(_revealed % 2 == 0 ? Sfx.Revive : Sfx.Coin, 0.7f);
                _revealed++;
            }
            foreach (Text line in _lines)
            {
                Transform t = line.rectTransform;
                if (t.localScale.x > 1f) t.localScale = Vector3.one * Mathf.MoveTowards(t.localScale.x, 1f, Time.unscaledDeltaTime * 2f);
            }
        }

        // A bust fell: no more control; the results come after the replay.
        private void OnEnded(Team winner)
        {
            SetLocked(true);
            if (_replay == null || _replay.Done) Show();
        }

        private void Show()
        {
            if (_director == null || !_director.Clock.IsOver || _shownAt >= 0f) return;
            Team winner = _director.Clock.Winner;
            PlayerVitals me = LocalPlayer.Root != null ? LocalPlayer.Root.GetComponent<PlayerVitals>() : null;
            bool won = me == null || me.Team == winner;
            _headline.text = Localizer.Get(won ? "results.victory" : "results.defeat");
            _headline.color = _sign.color = winner == Team.Blue ? blue : orange;
            UiFactory.SetTeamSign(_sign, winner, SignSize);
            _medal.color = Color.Lerp(_headline.color, UiStyle.Ink, 0.35f);
            _face.sprite = UiTheme.FaceOf(winner, Core.Bust.BustMood.Haughty);
            _face.enabled = _face.sprite != null;
            _winner.text = Localizer.Table != null
                ? Localizer.Table.Format("results.teamWins", Localizer.Get("team." + winner))
                : Localizer.Get("results.teamWins");
            _titles = _director.Results();
            _revealed = 0;
            foreach (Text line in _lines) line.text = string.Empty;
            bool online = _director.GetComponent<NetworkMatch>() is NetworkMatch nm && nm.IsSpawned;
            _rematch.gameObject.SetActive(Net.HasAuthority);
            _shuffle.gameObject.SetActive(Net.HasAuthority && online); // teams and lobby only exist online
            _lobby.gameObject.SetActive(Net.HasAuthority && online);
            _waiting.gameObject.SetActive(!Net.HasAuthority);
            _panel.SetActive(true);
            _shownAt = Time.unscaledTime;
            SfxPlayer.Play2D(won ? Sfx.Jingle : Sfx.KnockOut, 0.8f);
        }

        private void OnRestarted()
        {
            _panel.SetActive(false);
            _shownAt = -1f;
            _titles.Clear();
            if (_director.InLobby) return; // the lobby keeps the controls off and the cursor free
            SetLocked(false);
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }

        // 0: rematch, 1: rematch with shuffled teams, 2: back to the lobby.
        private void OnChoice(int choice)
        {
            SfxPlayer.Play2D(Sfx.ShopOpen, 0.6f);
            if (_director == null) return;
            if (choice == 2) _director.AuthorityBackToLobby();
            else _director.AuthorityRematch(shuffleTeams: choice == 1);
        }

        private static void SetLocked(bool locked)
        {
            if (LocalPlayer.Root != null && LocalPlayer.Root.TryGetComponent(out PlayerInputReader input)) input.Locked = locked;
        }

        private static void KeepCursorFree()
        {
            if (Cursor.lockState == CursorLockMode.None && Cursor.visible) return;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }
    }
}
