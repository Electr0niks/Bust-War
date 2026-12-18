using BustWars.Core.Config;
using BustWars.Core.Economy;
using BustWars.Core.Inventory;

namespace BustWars.Core.Tests;

/// <summary>Base counter (GDD section 8): prices, greyed reasons, team purchases.</summary>
public class ShopTests
{
    private readonly BalanceConfig _cfg = TestConfig.Load();

    private PlayerInventory WithGold(int gold)
    {
        var inv = new PlayerInventory(_cfg.player.inventorySlots, _cfg.player.maxStack);
        if (gold > 0) inv.Add(ItemIds.Gold, gold);
        return inv;
    }

    [Theory]
    [InlineData("crate", 2)]
    [InlineData("bricks3", 3)]
    [InlineData("planks4", 3)]
    [InlineData("stoneWall", 6)]
    [InlineData("platform", 2)]
    [InlineData("ramp", 2)]
    [InlineData("teamDoor", 8)]
    [InlineData("arrows5", 5)]
    [InlineData("bat", 10)]
    [InlineData("pickaxe", 12)]
    [InlineData("bow", 15)]
    [InlineData("mallet", 25)]
    [InlineData("reinforcedPedestal", 20)]
    [InlineData("baseGenUpgrade", 30)]
    public void Prices_match_the_gdd(string id, int price)
    {
        Assert.Equal(price, Shop.Find(Shop.Articles(_cfg), id)!.Price);
    }

    [Fact]
    public void Buying_pays_and_fills_the_hotbar()
    {
        var inv = WithGold(10);
        var bricks = Shop.Find(Shop.Articles(_cfg), "bricks3")!;
        Assert.Equal(ShopRefusal.None, Shop.TryBuy(inv, bricks, false));
        Assert.Equal(7, inv.CountOf(ItemIds.Gold));
        Assert.Equal(3, inv.CountOf(ItemIds.Brick));
    }

    [Fact]
    public void Too_expensive_says_how_much_is_missing()
    {
        var inv = WithGold(4);
        var mallet = Shop.Find(Shop.Articles(_cfg), ItemIds.Mallet)!;
        Assert.Equal(ShopRefusal.NotEnoughGold, Shop.TryBuy(inv, mallet, false));
        Assert.Equal(21, Shop.MissingGold(inv, mallet));
        Assert.Equal(4, inv.CountOf(ItemIds.Gold));
    }

    [Fact]
    public void Full_hotbar_refuses_a_new_kind_of_item()
    {
        var inv = WithGold(50);
        inv.Add(ItemIds.Bat, 1);
        inv.Add(ItemIds.Bow, 1);
        inv.Add(ItemIds.Pickaxe, 1);
        inv.Add(ItemIds.Mallet, 1);
        var crate = Shop.Find(Shop.Articles(_cfg), ItemIds.Crate)!;
        Assert.Equal(ShopRefusal.InventoryFull, Shop.Check(inv, crate, false));
    }

    [Fact]
    public void Paying_the_last_gold_frees_its_slot()
    {
        var inv = WithGold(10);
        inv.Add(ItemIds.Bat, 1);
        inv.Add(ItemIds.Bow, 1);
        inv.Add(ItemIds.Pickaxe, 1);
        inv.Add(ItemIds.Mallet, 1);
        var bat = Shop.Find(Shop.Articles(_cfg), ItemIds.Bat)!;
        Assert.Equal(ShopRefusal.None, Shop.TryBuy(inv, bat, false));
        Assert.Equal(0, inv.CountOf(ItemIds.Gold));
    }

    [Fact]
    public void Team_upgrade_is_bought_once_and_only_costs_gold()
    {
        var inv = WithGold(40);
        var upgrade = Shop.Find(Shop.Articles(_cfg), "baseGenUpgrade")!;
        Assert.True(upgrade.IsTeamUpgrade);
        Assert.Equal(ShopRefusal.None, Shop.TryBuy(inv, upgrade, false));
        Assert.Equal(10, inv.CountOf(ItemIds.Gold));
        Assert.Equal(ShopRefusal.AlreadyBought, Shop.Check(WithGold(99), upgrade, true));
    }

    [Fact]
    public void Unknown_article_is_refused()
    {
        Assert.Equal(ShopRefusal.Unknown, Shop.Check(WithGold(99), Shop.Find(Shop.Articles(_cfg), "nope"), false));
    }
}
