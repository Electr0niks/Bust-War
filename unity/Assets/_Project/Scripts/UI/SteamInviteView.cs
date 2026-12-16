using System.Collections.Generic;
using BustWars.Game.Audio;
using BustWars.Game.Network;
using UnityEngine;
using UnityEngine.UI;

namespace BustWars.Game.UI
{
    /// <summary>
    /// Steam friends inside the game: the host picks who to invite, the invited player gets a "Join" button on the
    /// main menu. The Steam overlay is not used: it only exists when the game was started from Steam.
    /// </summary>
    public sealed class SteamInviteView : MonoBehaviour
    {
        private const int Rows = 8;
        private const float RowM = 56f;

        private SteamLobby _lobby;
        private GameObject _openButton;
        private GameObject _list;
        private readonly List<Button> _rows = new List<Button>();
        private Button _next;
        private Text _empty;
        private List<SteamFriend> _friends = new List<SteamFriend>();
        private readonly HashSet<ulong> _invited = new HashSet<ulong>();
        private int _page;
        private GameObject _received;
        private Text _receivedText;

        public bool IsOpen => _list != null && _list.activeSelf;

        public void Build(SteamLobby lobby)
        {
            _lobby = lobby;
            Canvas canvas = UiFactory.CreateCanvas(transform, "InviteCanvas", 55, clickable: true);
            var center = new Vector2(0.5f, 0.5f);
            Button open = UiFactory.Button(canvas.transform, "Invite", new Vector2(1f, 1f), new Vector2(-150f, -50f), new Vector2(250f, 50f),
                Localizer.Get("lobby.inviteFriends"));
            open.onClick.AddListener(Open);
            _openButton = open.gameObject;
            _openButton.SetActive(false);
            _list = new GameObject("Friends", typeof(RectTransform));
            _list.transform.SetParent(canvas.transform, false);
            UiFactory.Image(_list.transform, "Dim", center, Vector2.zero, new Vector2(4000f, 3000f), UiStyle.Dim).raycastTarget = true;
            Transform window = UiFactory.Window(_list.transform, "Window", center, Vector2.zero, new Vector2(640f, 700f)).transform;
            UiFactory.Text(window, "Title", center, new Vector2(0f, 300f), new Vector2(600f, 60f), 40).text = Localizer.Get("lobby.inviteFriends");
            for (int i = 0; i < Rows; i++)
            {
                int row = i;
                Button b = UiFactory.Button(window, "Friend" + i, center, new Vector2(0f, 225f - i * RowM), new Vector2(560f, 50f), string.Empty, UiStyle.Slate);
                b.onClick.AddListener(() => Invite(row));
                _rows.Add(b);
            }
            _empty = UiFactory.Text(window, "Empty", center, new Vector2(0f, 60f), new Vector2(540f, 200f), 24);
            _empty.horizontalOverflow = HorizontalWrapMode.Wrap;
            _empty.text = Localizer.Get("invite.nobody");
            _next = UiFactory.Button(window, "Next", center, new Vector2(-145f, -290f), new Vector2(270f, 60f), Localizer.Get("invite.more"), UiStyle.Muted);
            _next.onClick.AddListener(NextPage);
            Button close = UiFactory.Button(window, "Close", center, new Vector2(145f, -290f), new Vector2(270f, 60f), Localizer.Get("invite.close"));
            close.onClick.AddListener(Close);
            _list.SetActive(false);

            _received = UiFactory.Window(canvas.transform, "Received", new Vector2(0.5f, 1f), new Vector2(0f, -90f), new Vector2(760f, 110f)).gameObject;
            _receivedText = UiFactory.Text(_received.transform, "Who", center, new Vector2(-140f, 0f), new Vector2(430f, 80f), 24);
            _receivedText.horizontalOverflow = HorizontalWrapMode.Wrap;
            Button join = UiFactory.Button(_received.transform, "JoinFriend", center, new Vector2(210f, 0f), new Vector2(170f, 60f), Localizer.Get("net.join"));
            join.onClick.AddListener(AcceptInvite);
            Button ignore = UiFactory.Button(_received.transform, "Ignore", center, new Vector2(334f, 0f), new Vector2(60f, 60f), "×", UiStyle.Muted);
            ignore.onClick.AddListener(() => _received.SetActive(false));
            _received.SetActive(false);
            _lobby.Invited += OnInvited;
        }

        private void OnDestroy()
        {
            if (_lobby != null) _lobby.Invited -= OnInvited;
        }

        public void Open()
        {
            _friends = SteamLobby.OnlineFriends();
            _page = 0;
            _list.SetActive(true);
            Refresh();
            SfxPlayer.Play2D(Sfx.ShopOpen, 0.5f);
        }

        public void Close()
        {
            if (!IsOpen) return;
            _list.SetActive(false);
            SfxPlayer.Play2D(Sfx.ShopClose, 0.5f);
        }

        private void Update()
        {
            if (_lobby == null) return;
            // In the lobby, then from the pause menu during a match: a button is no use while the mouse is captured.
            bool canInvite = _lobby.HasLobby && Cursor.lockState != CursorLockMode.Locked && !Match.MatchDirector.TrainingRequested;
            if (_openButton.activeSelf != canInvite) _openButton.SetActive(canInvite);
            if (IsOpen && !canInvite) _list.SetActive(false);
            if (_received.activeSelf && _lobby.HasLobby) _received.SetActive(false);
        }

        private void NextPage()
        {
            _page = (_page + 1) * Rows < _friends.Count ? _page + 1 : 0;
            Refresh();
        }

        private void Refresh()
        {
            for (int i = 0; i < Rows; i++)
            {
                int index = _page * Rows + i;
                bool used = index < _friends.Count;
                _rows[i].gameObject.SetActive(used);
                if (!used) continue;
                SteamFriend f = _friends[index];
                bool invited = _invited.Contains(f.Id);
                string key = invited ? "invite.sent" : f.InThisGame ? "invite.inGame" : null;
                _rows[i].GetComponentInChildren<Text>().text = key != null && Localizer.Table != null ? Localizer.Table.Format(key, f.Name) : f.Name;
                UiFactory.Paint(_rows[i], invited ? UiStyle.Green : UiStyle.Slate);
            }
            _empty.gameObject.SetActive(_friends.Count == 0);
            _next.gameObject.SetActive(_friends.Count > Rows);
        }

        private void Invite(int row)
        {
            int index = _page * Rows + row;
            if (index >= _friends.Count) return;
            bool sent = _lobby.Invite(_friends[index].Id);
            if (sent) _invited.Add(_friends[index].Id);
            SfxPlayer.Play2D(sent ? Sfx.Coin : Sfx.Denied, 0.6f);
            Refresh();
        }

        private void OnInvited(string friend)
        {
            _receivedText.text = Localizer.Table != null ? Localizer.Table.Format("invite.received", friend) : friend;
            _received.SetActive(true);
            SfxPlayer.Play2D(Sfx.Coin, 0.8f);
        }

        private void AcceptInvite()
        {
            _received.SetActive(false);
            _lobby.AcceptInvite();
        }
    }
}
