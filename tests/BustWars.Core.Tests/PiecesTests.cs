using BustWars.Core.Building;
using BustWars.Core.Config;
using BustWars.Core.Economy;
using BustWars.Core.Inventory;
using BustWars.Core.Match;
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

public class JoiningPiecesTests
{
    private readonly BalanceConfig _cfg = TestConfig.Load();

    private bool Walls(float dx, float dz, bool turned) => Pieces.MayJoin(_cfg.building, StructureKind.StoneWall, 1f, 0.25f,
        StructureKind.StoneWall, turned ? 0.25f : 1f, turned ? 1f : 0.25f, dx, dz);

    [Fact]
    public void Two_walls_close_a_corner_on_the_grid() => Assert.True(Walls(1f, 1f, turned: true));

    [Fact]
    public void A_wall_can_start_from_the_middle_of_another() => Assert.True(Walls(0f, 1f, turned: true));

    [Fact]
    public void A_wall_fills_a_gap_narrower_than_itself() => Assert.True(Walls(1f, 0f, turned: false));

    [Fact]
    public void Two_walls_never_share_the_same_place()
    {
        Assert.False(Walls(0f, 0f, turned: false));
        Assert.False(Walls(0f, 0f, turned: true));
    }

    [Fact]
    public void A_floor_reaches_the_foot_of_a_wall_but_does_not_run_through_it()
    {
        bool Floor(float dz) => Pieces.MayJoin(_cfg.building, StructureKind.Platform, 1f, 1f, StructureKind.StoneWall, 1f, 0.25f, 0f, dz);
        Assert.True(Floor(1f));
        Assert.False(Floor(0f));
    }

    [Theory]
    [InlineData(1f, 2f)]
    [InlineData(-1f, -2f)]
    [InlineData(2f, 2f)]
    [InlineData(0f, 0f)]
    public void Walls_in_a_row_go_edge_to_edge(float aimed, float expected) =>
        Assert.Equal(expected, Pieces.BesideInRow(aimed, 0f, 2f), 0.001f);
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

public class DefenseTests
{
    private readonly BalanceConfig _cfg = TestConfig.Load();

    [Theory]
    [InlineData(ItemIds.TeamDoor, StructureKind.TeamDoor)]
    [InlineData(ItemIds.SlipperyFloor, StructureKind.SlipperyFloor)]
    [InlineData(ItemIds.Trampoline, StructureKind.Trampoline)]
    [InlineData(ItemIds.Fan, StructureKind.Fan)]
    public void Effect_defenses_are_placed_from_the_bar(string itemId, StructureKind expected)
    {
        Assert.True(ItemIds.IsPlaceable(itemId));
        Assert.True(Pieces.TryKindOf(itemId, out StructureKind kind));
        Assert.Equal(expected, kind);
    }

    [Fact]
    public void A_team_door_is_as_high_as_a_stone_wall_and_a_trampoline_is_a_small_step()
    {
        Assert.Equal(_cfg.building.stoneWallHeightM, Pieces.Size(_cfg, StructureKind.TeamDoor).HeightM, 0.001f);
        Assert.True(Pieces.Size(_cfg, StructureKind.Trampoline).HeightM <= _cfg.movement.stepHeightM);
        Assert.True(Pieces.Size(_cfg, StructureKind.SlipperyFloor).HeightM <= _cfg.movement.stepHeightM);
    }

    [Theory]
    [InlineData(StructureKind.TeamDoor, false)]
    [InlineData(StructureKind.SlipperyFloor, false)]
    [InlineData(StructureKind.Trampoline, false)]
    [InlineData(StructureKind.Fan, true)]
    [InlineData(StructureKind.StoneWall, false)]
    public void Defenses_spare_their_own_team_except_the_fan(StructureKind kind, bool actsOnOwnTeam)
    {
        Assert.Equal(actsOnOwnTeam, DefenseRules.ActsOn(kind, Team.Blue, Team.Blue));
        Assert.Equal(kind != StructureKind.StoneWall, DefenseRules.ActsOn(kind, Team.Blue, Team.Orange));
    }

    [Theory]
    [InlineData(3f, 0f, true)]
    [InlineData(-0.5f, 0f, false)]
    [InlineData(6.5f, 0f, false)]
    [InlineData(3f, 0.9f, false)]
    public void A_fan_blows_straight_ahead_up_to_its_range(float along, float across, bool expected)
    {
        Assert.Equal(expected, DefenseRules.InFanStream(along, across, _cfg.defenses.fanRangeM, 0.85f));
    }

    [Fact]
    public void Every_effect_defense_is_sold_in_the_defenses_tab()
    {
        foreach (string id in new[] { ItemIds.TeamDoor, ItemIds.SlipperyFloor, ItemIds.Trampoline, ItemIds.Fan })
            Assert.Contains(Shop.Articles(_cfg), a => a.ItemId == id && a.Tab == ShopTab.Defenses);
    }
}

public class BustDefenseTests
{
    private readonly BalanceConfig _cfg = TestConfig.Load();

    [Theory]
    [InlineData(ItemIds.GlassBell, StructureKind.GlassBell, true)]
    [InlineData(ItemIds.SafetyNet, StructureKind.SafetyNet, true)]
    [InlineData(ItemIds.Plank, StructureKind.Plank, false)]
    public void The_bell_and_the_net_fit_themselves_onto_the_bust(string itemId, StructureKind expected, bool attaches)
    {
        Assert.True(ItemIds.IsPlaceable(itemId));
        Assert.True(Pieces.TryKindOf(itemId, out StructureKind kind));
        Assert.Equal(expected, kind);
        Assert.Equal(attaches, Pieces.AttachesToBust(kind));
    }

    [Fact]
    public void The_glass_bell_covers_the_pedestal()
    {
        PieceSize bell = Pieces.Size(_cfg, StructureKind.GlassBell);
        Assert.True(bell.WidthM > 2f * _cfg.building.pedestalRadiusM);
        Assert.True(bell.HeightM <= _cfg.building.maxHeightM);
    }

    [Theory]
    [InlineData(1f, 0f, 90f)]
    [InlineData(0f, -1f, 180f)]
    [InlineData(1f, 1.1f, 45f)]
    [InlineData(-1f, 0.05f, 270f)]
    public void A_wedge_faces_out_from_the_bust_by_eighth_turns(float dx, float dz, float expectedYaw)
    {
        Assert.Equal(expectedYaw, Pieces.WedgeYawDeg(dx, dz, _cfg.building.rotateStepDeg), 0.01f);
    }

    [Fact]
    public void The_bell_and_the_net_are_sold_in_the_defenses_tab()
    {
        Assert.Contains(Shop.Articles(_cfg), a => a.ItemId == ItemIds.GlassBell && a.Tab == ShopTab.Defenses);
        Assert.Contains(Shop.Articles(_cfg), a => a.ItemId == ItemIds.SafetyNet && a.Tab == ShopTab.Defenses);
    }
}
