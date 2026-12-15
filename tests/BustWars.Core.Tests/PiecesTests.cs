using BustWars.Core.Building;
using BustWars.Core.Config;
using BustWars.Core.Economy;
using BustWars.Core.Inventory;
using Xunit;

namespace BustWars.Core.Tests;

public class PiecesTests
{
    private readonly BalanceConfig _cfg = TestConfig.Load();

    [Theory]
    [InlineData(ItemIds.Plank, StructureKind.Plank)]
    [InlineData(ItemIds.StoneWall, StructureKind.StoneWall)]
    [InlineData(ItemIds.Platform, StructureKind.Platform)]
    [InlineData(ItemIds.Ramp, StructureKind.Ramp)]
    public void Placeable_items_place_their_piece(string itemId, StructureKind expected)
    {
        Assert.True(ItemIds.IsPlaceable(itemId));
        Assert.True(Pieces.TryKindOf(itemId, out StructureKind kind));
        Assert.Equal(expected, kind);
    }

    [Fact]
    public void Weapons_and_gold_are_not_placed()
    {
        Assert.False(ItemIds.IsPlaceable(ItemIds.Mallet));
        Assert.False(ItemIds.IsPlaceable(ItemIds.Gold));
        Assert.False(Pieces.TryKindOf(ItemIds.Crate, out _));
    }

    [Fact]
    public void The_plank_is_still_thrown_with_the_right_button()
    {
        Assert.True(ItemIds.IsThrowable(ItemIds.Plank));
        Assert.False(ItemIds.IsThrowable(ItemIds.StoneWall));
    }

    [Fact]
    public void Heights_follow_the_GDD()
    {
        Assert.Equal(_cfg.building.plankHeightM, Pieces.Size(_cfg, StructureKind.Plank).HeightM);
        Assert.Equal(_cfg.building.stoneWallHeightM, Pieces.Size(_cfg, StructureKind.StoneWall).HeightM);
        // The jump (1.2 m) clears a plank but not a stone wall (section 9).
        Assert.True(Pieces.Size(_cfg, StructureKind.Plank).HeightM < 1.2f);
        Assert.True(Pieces.Size(_cfg, StructureKind.StoneWall).HeightM > 1.2f);
    }

    [Theory]
    [InlineData(0.4f, 1f, 0f)]
    [InlineData(0.6f, 1f, 1f)]
    [InlineData(-1.5f, 1f, -2f)]
    [InlineData(3.2f, 0f, 3.2f)]
    public void Positions_snap_to_the_grid(float value, float grid, float expected)
    {
        Assert.Equal(expected, Pieces.Snap(value, grid), 0.0001f);
    }

    [Theory]
    [InlineData(10f, 0, 0f)]
    [InlineData(50f, 0, 90f)]
    [InlineData(-100f, 0, 270f)]
    [InlineData(350f, 1, 90f)]
    [InlineData(0f, 3, 270f)]
    public void Orientation_follows_the_look_then_R(float look, int extra, float expected)
    {
        Assert.Equal(expected, Pieces.AutoYawDeg(look, 90f, extra), 0.0001f);
    }

    [Fact]
    public void The_shop_sells_the_first_pieces_in_the_defenses_tab()
    {
        var articles = Shop.Articles(_cfg);
        foreach (string id in new[] { "planks4", ItemIds.Platform, ItemIds.Ramp, ItemIds.StoneWall })
            Assert.Equal(ShopTab.Defenses, Shop.Find(articles, id).Tab);
        Assert.Equal(_cfg.shop.stoneWall, Shop.Find(articles, ItemIds.StoneWall).Price);
        Assert.Equal(_cfg.shop.platform, Shop.Find(articles, ItemIds.Platform).Price);
    }
}

public class PieceDamageTests
{
    private readonly BalanceConfig _cfg = TestConfig.Load();

    [Theory]
    [InlineData(ItemIds.Pickaxe, DamageSource.Pickaxe)]
    [InlineData(ItemIds.Mallet, DamageSource.Mallet)]
    [InlineData(ItemIds.Bat, DamageSource.Bat)]
    [InlineData(ItemIds.Bow, DamageSource.Hand)]
    [InlineData(null, DamageSource.Hand)]
    public void A_swing_hits_pieces_with_the_weapon_in_hand(string itemId, DamageSource expected)
    {
        Assert.Equal(expected, StructureRules.MeleeSource(itemId));
    }

    [Fact]
    public void Only_crates_and_bricks_damage_pieces_when_thrown()
    {
        Assert.True(StructureRules.ThrownSource(ItemIds.Brick, out DamageSource brick));
        Assert.Equal(DamageSource.Brick, brick);
        Assert.True(StructureRules.ThrownSource(ItemIds.Crate, out DamageSource crate));
        Assert.Equal(DamageSource.Crate, crate);
        Assert.False(StructureRules.ThrownSource(ItemIds.Plank, out _));
        Assert.False(StructureRules.ThrownSource(ItemIds.Gold, out _));
    }

    [Fact]
    public void The_fraction_left_drives_the_cracks()
    {
        var wall = new StructureHealth(_cfg, StructureKind.StoneWall);
        Assert.Equal(1f, StructureRules.Fraction(_cfg, StructureKind.StoneWall, wall.Hp), 0.001f);
        wall.ApplyHit(DamageSource.Pickaxe);
        Assert.Equal(0.75f, StructureRules.Fraction(_cfg, StructureKind.StoneWall, wall.Hp), 0.001f);
        wall.ApplyHit(DamageSource.Bomb);
        Assert.Equal(0f, StructureRules.Fraction(_cfg, StructureKind.StoneWall, wall.Hp), 0.001f);
    }
}
