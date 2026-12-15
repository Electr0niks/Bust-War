using System;
using System.Collections.Generic;
using BustWars.Core.Config;
using BustWars.Core.Economy;
using BustWars.Game.Audio;
using BustWars.Game.Combat;
using BustWars.Game.Config;
using BustWars.Game.Inventory;
using BustWars.Game.Network;
using BustWars.Game.Player;
using UnityEngine;

namespace BustWars.Game.Economy
{
    /// <summary>
    /// M3 step 3: buying at the base counter (GDD section 8). E while looking at one's own counter opens the
    /// shop (the mouse is freed, walking still works), E or Escape closes it, walking away closes it too.
    /// A click buys: offline the rules run here, online the host checks (counter in reach, gold, room) and pays.
    /// </summary>
    public sealed class PlayerShopper : MonoBehaviour
    {
        [SerializeField] private PlayerInputReader input;
        [SerializeField] private PlayerInventoryHolder holder;
        [SerializeField] private Transform view;

        private BalanceConfig _balance;
        private PlayerVitals _vitals;
        private PlayerActions _actions;
        private TeamEconomy _teams;

        private List<ShopArticle> _paid;
        private List<ShopArticle> _free;

        /// <summary>The counter's articles; everything is free in training.</summary>
        public List<ShopArticle> Articles => Match.MatchDirector.IsTraining ? _free : _paid;
        public bool IsOpen { get; private set; }
        /// <summary>The crosshair is on this player's own counter, within reach (hint "E: shop").</summary>
        public bool LooksAtOwnCounter { get; private set; }
        public PlayerInventoryHolder Holder => holder;
        public Core.Match.Team Team => _vitals != null ? _vitals.Team : Core.Match.Team.Blue;

        /// <summary>The shop opened or closed (local player).</summary>
        public event Action<bool> OpenChanged;

        private void Awake()
        {
            _balance = BalanceLoader.Current;
            if (_balance == null) { enabled = false; return; }
            _paid = Shop.Articles(_balance);
            _free = Shop.Articles(_balance, free: true);
            _vitals = GetComponent<PlayerVitals>();
            _actions = GetComponent<PlayerActions>();
        }

        private void OnDisable() => SetOpen(false);

#if UNITY_EDITOR || DEBUG
        // Test only: "-bwautobuy bat 20" makes the local player click "bat" 20 s after joining (automated network tests).
        private string _autoBuyId;
        private float _autoBuyAt = float.MaxValue;

        private void Start()
        {
            string[] args = Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length - 2; i++)
                if (args[i] == "-bwautobuy" && float.TryParse(args[i + 2], System.Globalization.NumberStyles.Float,
                        System.Globalization.CultureInfo.InvariantCulture, out float sec))
                {
                    _autoBuyId = args[i + 1];
                    _autoBuyAt = Time.time + sec;
                }
        }

        private void LateUpdate()
        {
            if (Time.time < _autoBuyAt) return;
            _autoBuyAt = float.MaxValue;
            Buy(_autoBuyId);
        }
#endif

        /// <summary>The scene's team purchases (null in scenes without bases).</summary>
        public TeamEconomy Teams => _teams != null ? _teams : (_teams = FindAnyObjectByType<TeamEconomy>());

        private void Update()
        {
            if (IsOpen)
            {
                LooksAtOwnCounter = false;
                bool dead = _vitals != null && _vitals.IsDead;
                if (input.ConsumeCancel() || input.InteractPressedInMenu || dead || !NearOwnCounter(transform.position, 0f))
                    SetOpen(false);
                return;
            }
            ShopCounter counter = CounterUnderCrosshair();
            LooksAtOwnCounter = counter != null && counter.Team == Team;
            if (!input.InteractPressed || counter == null) return;
            if (counter.Team != Team) { holder.OnRefused("shop.notYours"); return; }
            SetOpen(true);
        }

        private ShopCounter CounterUnderCrosshair()
        {
            if (!Physics.Raycast(view.position, view.forward, out RaycastHit hit, _balance.economy.shopRangeM + 1f, ~0,
                    QueryTriggerInteraction.Ignore))
                return null;
            return hit.collider.GetComponentInParent<ShopCounter>();
        }

        private void SetOpen(bool open)
        {
            if (IsOpen == open) return;
            IsOpen = open;
            if (input != null) input.MenuOpen = open;
            PlayerLook.LockCursor(!open);
            SfxPlayer.Play2D(open ? Sfx.ShopOpen : Sfx.ShopClose, 0.5f);
            OpenChanged?.Invoke(open);
        }

        /// <summary>Why the article is greyed for this player now (None: it can be bought).</summary>
        public ShopRefusal Check(ShopArticle article)
        {
            bool owned = article != null && Teams != null && Teams.Has(Team, article.Upgrade);
            return Shop.Check(holder.Inventory, article, owned);
        }

        /// <summary>Local player's click on an article.</summary>
        public void Buy(string articleId)
        {
            if (Net.HasAuthority) AuthorityBuy(articleId);
            else _actions.RequestBuy(articleId);
        }

        // Within reach of the counter of one's own team (tolerance for latency on the host).
        private bool NearOwnCounter(Vector3 position, float toleranceM)
        {
            ShopCounter counter = ShopCounter.Of(Team);
            return counter != null && counter.DistanceTo(position + Vector3.up * 0.9f) <= _balance.economy.shopRangeM + toleranceM;
        }

        /// <summary>
        /// Rules of a purchase (offline or host): one's own counter within reach, alive, the gold and the room.
        /// Returns whether it was bought; a refusal is shown to the buyer with its reason.
        /// </summary>
        public bool AuthorityBuy(string articleId)
        {
            ShopArticle article = Shop.Find(Articles, articleId);
            if (article == null) return false;
            if (_vitals != null && _vitals.IsDead) return false;
            if (!NearOwnCounter(transform.position, 1f)) { holder.OnRefused("shop.tooFar"); return false; }

            bool owned = Teams != null && Teams.Has(Team, article.Upgrade);
            if (article.IsTeamUpgrade && Teams == null) return false;
            ShopRefusal refusal = Shop.TryBuy(holder.Inventory, article, owned);
            if (refusal != ShopRefusal.None)
            {
                holder.OnRefused(RefusalKey(refusal));
                return false;
            }
            if (article.IsTeamUpgrade) Teams.AuthorityApply(Team, article.Upgrade);
            int filled = article.IsTeamUpgrade ? -1 : SlotOf(article.ItemId);
            holder.OnContentsChanged(filled);
            if (Net.IsOnline) _actions.SendInventoryToOwner(filled);
            if (holder.isActiveAndEnabled) PlayPurchase(); // the host's own player; others hear it via their client
            else if (Net.IsOnline) _actions.AnnouncePurchase();
            return true;
        }

        public static string RefusalKey(ShopRefusal refusal)
        {
            switch (refusal)
            {
                case ShopRefusal.NotEnoughGold: return "shop.notEnoughGold";
                case ShopRefusal.InventoryFull: return "shop.inventoryFull";
                case ShopRefusal.AlreadyBought: return "shop.alreadyBought";
                default: return "shop.unavailable";
            }
        }

        private int SlotOf(string itemId)
        {
            var inv = holder.Inventory;
            for (int i = 0; i < inv.SlotCount; i++)
                if (inv[i].ItemId == itemId) return i;
            return -1;
        }

        /// <summary>The buyer hears the till (local player only).</summary>
        public void PlayPurchase() => SfxPlayer.Play2D(Sfx.Purchase, 0.7f);
    }
}
