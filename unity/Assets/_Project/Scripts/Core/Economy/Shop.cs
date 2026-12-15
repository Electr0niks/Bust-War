using System.Collections.Generic;
using BustWars.Core.Config;
using BustWars.Core.Inventory;

namespace BustWars.Core.Economy
{
    public enum ShopTab { Weapons, Items, Defenses, Team }

    /// <summary>Team purchases: bought once for the whole team (GDD section 8).</summary>
    public enum TeamUpgrade { None, BaseGenerator, ReinforcedPedestal }

    /// <summary>Why an article cannot be bought right now (the shop shows it on the greyed button).</summary>
    public enum ShopRefusal { None, NotEnoughGold, InventoryFull, AlreadyBought, Unknown }

    /// <summary>One line of the base counter: what it gives and what it costs.</summary>
    public sealed class ShopArticle
    {
        public ShopArticle(string id, ShopTab tab, string itemId, int count, int price, TeamUpgrade upgrade = TeamUpgrade.None)
        {
            Id = id;
            Tab = tab;
            ItemId = itemId;
            Count = count;
            Price = price;
            Upgrade = upgrade;
        }

        public string Id { get; }
        public ShopTab Tab { get; }
        /// <summary>Item put in the hotbar (null for a team upgrade).</summary>
        public string ItemId { get; }
        public int Count { get; }
        public int Price { get; }
        public TeamUpgrade Upgrade { get; }
        public bool IsTeamUpgrade => Upgrade != TeamUpgrade.None;
    }

    /// <summary>
    /// The base counter (GDD section 8): weapons, items and team purchases, priced from balance.json.
    /// Defenses arrive piece by piece during M4.
    /// </summary>
    public static class Shop
    {
        /// <param name="free">Training (GDD section 13, M5): every price is 0.</param>
        public static List<ShopArticle> Articles(BalanceConfig cfg, bool free = false)
        {
            List<ShopArticle> list = PricedArticles(cfg);
            if (!free) return list;
            for (int i = 0; i < list.Count; i++)
            {
                ShopArticle a = list[i];
                list[i] = new ShopArticle(a.Id, a.Tab, a.ItemId, a.Count, 0, a.Upgrade);
            }
            return list;
        }

        private static List<ShopArticle> PricedArticles(BalanceConfig cfg)
        {
            WeaponsConfig w = cfg.weapons;
            return new List<ShopArticle>
            {
                new ShopArticle(ItemIds.Pickaxe, ShopTab.Weapons, ItemIds.Pickaxe, 1, w.pickaxe.price),
                new ShopArticle(ItemIds.Bat, ShopTab.Weapons, ItemIds.Bat, 1, w.bat.price),
                new ShopArticle(ItemIds.Mallet, ShopTab.Weapons, ItemIds.Mallet, 1, w.mallet.price),
                new ShopArticle(ItemIds.Bow, ShopTab.Weapons, ItemIds.Bow, 1, w.bow.price),
                new ShopArticle(ItemIds.Crate, ShopTab.Items, ItemIds.Crate, 1, w.crate.price),
                new ShopArticle("bricks3", ShopTab.Items, ItemIds.Brick, 3, w.brick.pricePer3),
                new ShopArticle("arrows5", ShopTab.Items, ItemIds.Arrow, 5, cfg.shop.arrows5),
                new ShopArticle("planks4", ShopTab.Defenses, ItemIds.Plank, 4, cfg.shop.planks4),
                new ShopArticle(ItemIds.Platform, ShopTab.Defenses, ItemIds.Platform, 1, cfg.shop.platform),
                new ShopArticle(ItemIds.Ramp, ShopTab.Defenses, ItemIds.Ramp, 1, cfg.shop.ramp),
                new ShopArticle(ItemIds.StoneWall, ShopTab.Defenses, ItemIds.StoneWall, 1, cfg.shop.stoneWall),
                new ShopArticle(ItemIds.TeamDoor, ShopTab.Defenses, ItemIds.TeamDoor, 1, cfg.shop.teamDoor),
                new ShopArticle(ItemIds.SlipperyFloor, ShopTab.Defenses, ItemIds.SlipperyFloor, 1, cfg.shop.slipperyFloor),
                new ShopArticle(ItemIds.Trampoline, ShopTab.Defenses, ItemIds.Trampoline, 1, cfg.shop.trampoline),
                new ShopArticle(ItemIds.Fan, ShopTab.Defenses, ItemIds.Fan, 1, cfg.shop.fan),
                new ShopArticle(ItemIds.GlassBell, ShopTab.Defenses, ItemIds.GlassBell, 1, cfg.shop.glassBell),
                new ShopArticle(ItemIds.SafetyNet, ShopTab.Defenses, ItemIds.SafetyNet, 1, cfg.shop.safetyNet),
                new ShopArticle("baseGenUpgrade", ShopTab.Team, null, 0, cfg.shop.baseGenUpgrade, TeamUpgrade.BaseGenerator),
                new ShopArticle("reinforcedPedestal", ShopTab.Team, null, 0, cfg.shop.reinforcedPedestal, TeamUpgrade.ReinforcedPedestal),
            };
        }

        public static ShopArticle Find(IReadOnlyList<ShopArticle> articles, string id)
        {
            if (articles == null) return null;
            for (int i = 0; i < articles.Count; i++)
                if (articles[i].Id == id) return articles[i];
            return null;
        }

        /// <param name="upgradeOwned">The team already has this upgrade.</param>
        public static ShopRefusal Check(PlayerInventory inventory, ShopArticle article, bool upgradeOwned)
        {
            if (article == null) return ShopRefusal.Unknown;
            if (article.IsTeamUpgrade && upgradeOwned) return ShopRefusal.AlreadyBought;
            if (inventory.CountOf(ItemIds.Gold) < article.Price) return ShopRefusal.NotEnoughGold;
            if (article.IsTeamUpgrade) return ShopRefusal.None;
            return ShopRules.CanBuy(inventory, article.ItemId, article.Count, article.Price)
                ? ShopRefusal.None
                : ShopRefusal.InventoryFull;
        }

        /// <summary>Pays and fills the hotbar (a team upgrade is only paid here: the caller applies it).</summary>
        public static ShopRefusal TryBuy(PlayerInventory inventory, ShopArticle article, bool upgradeOwned)
        {
            ShopRefusal refusal = Check(inventory, article, upgradeOwned);
            if (refusal != ShopRefusal.None) return refusal;
            if (article.IsTeamUpgrade) inventory.TryRemove(ItemIds.Gold, article.Price);
            else ShopRules.TryBuy(inventory, article.ItemId, article.Count, article.Price);
            return ShopRefusal.None;
        }

        /// <summary>Gold still missing to afford the article (0 when affordable).</summary>
        public static int MissingGold(PlayerInventory inventory, ShopArticle article)
        {
            int missing = article.Price - inventory.CountOf(ItemIds.Gold);
            return missing > 0 ? missing : 0;
        }
    }
}
