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
    /// one line per article with its price; a click buys. A greyed button says why (gold missing, hotbar
    /// full, already bought). The window follows the local player's PlayerShopper.
    /// </summary>
    public sealed class ShopView : MonoBehaviour
    {
        private readonly ShopTab[] Tabs = { ShopTab.Weapons, ShopTab.Items, ShopTab.Defenses, ShopTab.Team };
        private const int MaxRows = 4;
        private const float RowHeight = 74f;

        private readonly Color Ready = new Color(1f, 0.85f, 0.3f, 0.95f);
        private readonly Color Greyed = new Color(0.32f, 0.32f, 0.34f, 0.95f);
        private readonly Color TabOn = new Color(1f, 0.85f, 0.3f, 0.95f);
        private readonly Color DarkText = new Color(0.1f, 0.1f, 0.1f);
        private readonly Color LightText = new Color(0.92f, 0.92f, 0.92f);
        private readonly Color TabOff = new Color(0.3f, 0.3f, 0.32f, 0.95f);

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
            public Image BuyImage;
            public Text BuyLabel;
            public string ArticleId;
        }

        private void Start()
        {
            Canvas canvas = UiFactory.CreateCanvas(transform, "ShopCanvas", 30);
            var middle = new Vector2(0.5f, 0.5f);
            Image panel = UiFactory.Image(canvas.transform, "ShopPanel", middle, Vector2.zero, new Vector2(1060f, 470f),
                new Color(0.08f, 0.08f, 0.1f, 0.92f));
            panel.raycastTarget = true;
            _panel = panel.gameObject;
            Transform p = panel.transform;

            Text title = UiFactory.Text(p, "Title", new Vector2(0.5f, 1f), new Vector2(-340f, -30f), new Vector2(340f, 40f), 30,
                TextAnchor.MiddleLeft);
            title.text = Localizer.Get("shop.title");
            _gold = UiFactory.Text(p, "Gold", new Vector2(0.5f, 1f), new Vector2(360f, -30f), new Vector2(300f, 40f), 26,
                TextAnchor.MiddleRight);
            _gold.color = new Color(1f, 0.85f, 0.3f);

            _tabButtons = new Button[Tabs.Length];
            for (int i = 0; i < Tabs.Length; i++)
            {
                ShopTab tab = Tabs[i];
                _tabButtons[i] = UiFactory.Button(p, "Tab" + tab, new Vector2(0.5f, 1f), new Vector2((i - (Tabs.Length - 1) * 0.5f) * 220f, -80f),
                    new Vector2(200f, 40f), Localizer.Get("shop.tab" + tab));
                _tabButtons[i].onClick.AddListener(() => SelectTab(tab));
            }

            _rows = new Row[MaxRows];
            for (int i = 0; i < MaxRows; i++) _rows[i] = CreateRow(p, i);

            _hint = UiFactory.Text(p, "Hint", new Vector2(0.5f, 0f), new Vector2(0f, 22f), new Vector2(600f, 30f), 20);
            _hint.color = new Color(1f, 1f, 1f, 0.6f);

            _panel.SetActive(false);
            LocalPlayer.Changed += Bind;
            Bind();
        }

        private Row CreateRow(Transform parent, int index)
        {
            var row = new Row();
            float y = -140f - index * RowHeight;
            Image bg = UiFactory.Image(parent, "Row" + index, new Vector2(0.5f, 1f), new Vector2(0f, y), new Vector2(1020f, RowHeight - 8f),
                new Color(1f, 1f, 1f, 0.06f));
            row.Root = bg.gameObject;
            row.Icon = UiFactory.Image(bg.transform, "Icon", new Vector2(0f, 0.5f), new Vector2(36f, 0f), new Vector2(40f, 40f), Color.white);
            row.Name = UiFactory.Text(bg.transform, "Name", new Vector2(0f, 0.5f), new Vector2(435f, 14f), new Vector2(750f, 30f), 24,
                TextAnchor.MiddleLeft);
            row.Description = UiFactory.Text(bg.transform, "Description", new Vector2(0f, 0.5f), new Vector2(435f, -15f),
                new Vector2(750f, 26f), 19, TextAnchor.MiddleLeft);
            row.Description.color = new Color(1f, 1f, 1f, 0.7f);
            row.Buy = UiFactory.Button(bg.transform, "Buy", new Vector2(1f, 0.5f), new Vector2(-120f, 0f), new Vector2(220f, 48f), "");
            row.BuyImage = row.Buy.GetComponent<Image>();
            row.BuyLabel = row.Buy.GetComponentInChildren<Text>();
            row.BuyLabel.fontSize = 20;
            row.BuyLabel.resizeTextForBestFit = true; // the longest refusals only just fit
            row.BuyLabel.resizeTextMinSize = 16;
            row.BuyLabel.resizeTextMaxSize = 20;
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
                bool on = Tabs[i] == _tab;
                _tabButtons[i].GetComponent<Image>().color = on ? TabOn : TabOff;
                _tabButtons[i].GetComponentInChildren<Text>().color = on ? DarkText : LightText;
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

            string iconId = a.IsTeamUpgrade ? ItemIds.Gold : a.ItemId;
            bool icon = _shopper.Holder.Catalog.TryGet(iconId, out ItemCatalog.Entry entry);
            row.Icon.enabled = icon;
            if (icon) row.Icon.color = entry.iconColor;

            ShopRefusal refusal = _shopper.Check(a);
            bool ok = refusal == ShopRefusal.None;
            row.Buy.interactable = ok;
            row.BuyImage.color = ok ? Ready : Greyed;
            row.BuyLabel.color = ok ? DarkText : LightText;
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
