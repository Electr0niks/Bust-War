using System.Collections.Generic;
using BustWars.Core.Economy;
using BustWars.Core.Inventory;
using BustWars.Game.Economy;
using BustWars.Game.Inventory;
using BustWars.Game.Network;
using BustWars.Game.Player;
using UnityEngine;
using UnityEngine.UI;

namespace BustWars.Game.UI
{
    /// <summary>
    /// M3 step 3: the shop window of the base counter (GDD section 8, docs/UI.md): tabs Weapons, Items, Team;
    /// one card per article with its picture and price; a click buys. A greyed button says why (gold missing, hotbar
    /// full, already bought). The window follows the local player's PlayerShopper.
    /// </summary>
    public sealed class ShopView : MonoBehaviour
    {
        private readonly ShopTab[] Tabs = { ShopTab.Weapons, ShopTab.Items, ShopTab.Defenses, ShopTab.Team };
        private const int Columns = 2;
        private const float CardWidth = 700f, CardHeight = 112f, CardGap = 12f;

        private GameObject _panel;
        private Text _gold;
        private Text _hint;
        private Button[] _tabButtons;
        private Row[] _rows;
        private ShopTab _tab = ShopTab.Weapons;
        private PlayerShopper _shopper;
        private TeamEconomy _teams;

        private sealed class Row
        {
            public GameObject Root;
            public Image Icon;
            public Text Name;
            public Text Description;
            public Button Buy;
            public Text BuyLabel;
            public string ArticleId;
        }

        private void Start()
        {
            Canvas canvas = UiFactory.CreateCanvas(transform, "ShopCanvas", 30, clickable: true);
            var middle = new Vector2(0.5f, 0.5f);
            Image panel = UiFactory.Window(canvas.transform, "ShopPanel", middle, new Vector2(0f, -20f), new Vector2(1480f, 820f)); // between the gauges and the hotbar
            _panel = panel.gameObject;
            Transform p = panel.transform;

            Text title = UiFactory.Text(p, "Title", new Vector2(0.5f, 1f), new Vector2(-500f, -52f), new Vector2(400f, 60f), 46,
                TextAnchor.MiddleLeft);
            title.text = Localizer.Get("shop.title");
            _gold = UiFactory.Text(p, "Gold", new Vector2(0.5f, 1f), new Vector2(540f, -52f), new Vector2(320f, 50f), 34,
                TextAnchor.MiddleRight);
            _gold.color = UiStyle.Gold;

            _tabButtons = new Button[Tabs.Length];
            for (int i = 0; i < Tabs.Length; i++)
            {
                ShopTab tab = Tabs[i];
                _tabButtons[i] = UiFactory.Button(p, "Tab" + tab, new Vector2(0.5f, 1f), new Vector2((i - (Tabs.Length - 1) * 0.5f) * 260f, -114f),
                    new Vector2(246f, 58f), Localizer.Get("shop.tab" + tab));
                _tabButtons[i].onClick.AddListener(() => SelectTab(tab));
            }

            int most = MostArticlesInATab(); // none may be left out: what is not shown cannot be bought
            _rows = new Row[most];
            for (int i = 0; i < most; i++) _rows[i] = CreateRow(p, i);

            _hint = UiFactory.Text(p, "Hint", new Vector2(0.5f, 0f), new Vector2(0f, 24f), new Vector2(900f, 30f), 22);
            _hint.color = UiStyle.Soft;

            _panel.SetActive(false);
            LocalPlayer.Changed += Bind;
            Bind();
        }

        private int MostArticlesInATab()
        {
            var counts = new int[Tabs.Length];
            foreach (ShopArticle a in Shop.Articles(Config.BalanceLoader.Current)) counts[System.Array.IndexOf(Tabs, a.Tab)]++;
            return Mathf.Max(counts);
        }

        private Row CreateRow(Transform parent, int index)
        {
            var row = new Row();
            float x = (index % Columns - (Columns - 1) * 0.5f) * (CardWidth + CardGap);
            float y = -206f - index / Columns * (CardHeight + CardGap);
            Image bg = UiFactory.Panel(parent, "Row" + index, new Vector2(0.5f, 1f), new Vector2(x, y), new Vector2(CardWidth, CardHeight), UiStyle.Row);
            row.Root = bg.gameObject;
            var left = new Vector2(0f, 0.5f);
            row.Icon = UiFactory.Picture(bg.transform, "Icon", left, new Vector2(60f, 0f), 96f, null);
            row.Name = UiFactory.Text(bg.transform, "Name", left, new Vector2(302f, 33f), new Vector2(370f, 32f), 27, TextAnchor.MiddleLeft);
            row.Description = UiFactory.Text(bg.transform, "Description", left, new Vector2(302f, -19f), new Vector2(370f, 68f), 21,
                TextAnchor.UpperLeft);
            row.Description.horizontalOverflow = HorizontalWrapMode.Wrap;
            row.Description.resizeTextForBestFit = true; // the longest ones take three lines
            row.Description.resizeTextMinSize = 17;
            row.Description.resizeTextMaxSize = 21;
            row.Description.color = UiStyle.Soft;
            row.Buy = UiFactory.Button(bg.transform, "Buy", new Vector2(1f, 0.5f), new Vector2(-104f, 0f), new Vector2(180f, 62f), "");
            row.BuyLabel = row.Buy.GetComponentInChildren<Text>();
            row.BuyLabel.horizontalOverflow = HorizontalWrapMode.Wrap;
            row.BuyLabel.resizeTextForBestFit = true; // the longest refusals only just fit
            row.BuyLabel.resizeTextMinSize = 16;
            row.BuyLabel.resizeTextMaxSize = 26;
            row.Buy.onClick.AddListener(() => OnBuy(row));
            return row;
        }

        // Follows the local player (it exists once this machine has joined a game).
        private void Bind()
        {
            Unbind();
            _shopper = LocalPlayer.Root != null ? LocalPlayer.Root.GetComponent<PlayerShopper>() : null;
            if (_shopper == null) return;
            _shopper.OpenChanged += OnOpenChanged;
            _shopper.Holder.Changed += Refresh;
            OnOpenChanged(_shopper.IsOpen);
        }

        private void Unbind()
        {
            if (_shopper != null)
            {
                _shopper.OpenChanged -= OnOpenChanged;
                _shopper.Holder.Changed -= Refresh;
            }
            _shopper = null;
            if (_panel != null) _panel.SetActive(false);
        }

        private void OnDestroy()
        {
            LocalPlayer.Changed -= Bind;
            Unbind();
            if (_teams != null) _teams.Bought -= OnTeamBought;
        }

        private void OnOpenChanged(bool open)
        {
            _panel.SetActive(open);
            if (open)
            {
                if (_teams == null && _shopper.Teams != null)
                {
                    _teams = _shopper.Teams;
                    _teams.Bought += OnTeamBought;
                }
                if (Localizer.Table != null) _hint.text = Localizer.Table.Format("shop.closeHint", KeyNames.Of(PlayerControls.Interact));
                Refresh();
            }
        }

        private void OnTeamBought(Core.Match.Team team, TeamUpgrade upgrade) => Refresh();

        private void SelectTab(ShopTab tab)
        {
            _tab = tab;
            Refresh();
        }

        private void OnBuy(Row row)
        {
            if (_shopper != null && row.ArticleId != null) _shopper.Buy(row.ArticleId);
        }

        private void Refresh()
        {
            if (_shopper == null || !_panel.activeSelf) return;
            PlayerInventory inv = _shopper.Holder.Inventory;
            _gold.text = Localizer.Table != null ? Localizer.Table.Format("shop.yourGold", inv.CountOf(ItemIds.Gold)) : "";
            for (int i = 0; i < Tabs.Length; i++)
            {
                UiFactory.Paint(_tabButtons[i], Tabs[i] == _tab ? UiStyle.Gold : UiStyle.Muted);
            }

            var shown = new List<ShopArticle>();
            foreach (ShopArticle a in _shopper.Articles)
                if (a.Tab == _tab) shown.Add(a);
            for (int i = 0; i < _rows.Length; i++)
            {
                Row row = _rows[i];
                bool has = i < shown.Count;
                row.Root.SetActive(has);
                if (!has) { row.ArticleId = null; continue; }
                Fill(row, shown[i], inv);
            }
        }

        private void Fill(Row row, ShopArticle a, PlayerInventory inv)
        {
            row.ArticleId = a.Id;
            string nameKey = a.IsTeamUpgrade ? "item." + a.Id : "item." + a.ItemId;
            string name = Localizer.Get(nameKey);
            row.Name.text = a.Count > 1 && Localizer.Table != null ? Localizer.Table.Format("shop.count", name, a.Count) : name;
            string descKey = "shop.desc." + a.Id;
            row.Description.text = Localizer.Table != null && Localizer.Table.Has(descKey) ? Localizer.Get(descKey) : string.Empty;

            row.Icon.sprite = UiTheme.IconOf(a.IsTeamUpgrade ? a.Id : a.ItemId);
            row.Icon.enabled = row.Icon.sprite != null;

            ShopRefusal refusal = _shopper.Check(a);
            bool ok = refusal == ShopRefusal.None;
            row.Buy.interactable = ok;
            UiFactory.Paint(row.Buy, ok ? UiStyle.Gold : UiStyle.Muted);
            if (Localizer.Table == null) return;
            switch (refusal)
            {
                case ShopRefusal.None: row.BuyLabel.text = Localizer.Table.Format("shop.price", a.Price); break;
                case ShopRefusal.NotEnoughGold: row.BuyLabel.text = Localizer.Table.Format("shop.missingGold", Shop.MissingGold(inv, a)); break;
                default: row.BuyLabel.text = Localizer.Get(PlayerShopper.RefusalKey(refusal)); break;
            }
        }
    }
}
