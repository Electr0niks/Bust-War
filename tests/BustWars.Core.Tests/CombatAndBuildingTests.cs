using BustWars.Core.Building;
using BustWars.Core.Combat;
using BustWars.Core.Config;
using BustWars.Core.Math;

namespace BustWars.Core.Tests;

public class CombatAndBuildingTests
{
    private readonly BalanceConfig _cfg = TestConfig.Load();

    // ---- Player health ----

    [Fact]
    public void Three_mallet_hits_kill()
    {
        var hp = new PlayerHealth(_cfg);
        hp.ApplyDamage(40, fromTeammate: false);
        hp.ApplyDamage(40, fromTeammate: false);
        Assert.False(hp.IsDead);
        hp.ApplyDamage(40, fromTeammate: false);
        Assert.True(hp.IsDead);
        Assert.Equal(DeathCause.Damage, hp.LastDeathCause);
    }

    [Fact]
    public void Teammates_never_hurt()
    {
        var hp = new PlayerHealth(_cfg);
        Assert.Equal(0f, hp.ApplyDamage(40, fromTeammate: true));
        Assert.Equal(100f, hp.Hp);
    }

    [Fact]
    public void Regenerates_after_five_quiet_seconds()
    {
        var hp = new PlayerHealth(_cfg);
        hp.ApplyDamage(50, fromTeammate: false);
        hp.Tick(4.9f);
        Assert.Equal(50f, hp.Hp, 0.001f);
        hp.Tick(0.1f); // reaches 5 s: regeneration starts
        hp.Tick(2f);
        Assert.InRange(hp.Hp, 59.4f, 60.6f);
        hp.Tick(60f);
        Assert.Equal(100f, hp.Hp);
    }

    [Fact]
    public void Void_kills_even_when_invulnerable_and_respawn_takes_five_seconds()
    {
        var hp = new PlayerHealth(_cfg);
        hp.FallIntoVoid();
        Assert.Equal(DeathCause.Void, hp.LastDeathCause);
        Assert.False(hp.Tick(4.9f));
        Assert.True(hp.Tick(0.2f));
        Assert.False(hp.IsDead);
        Assert.True(hp.IsInvulnerable);
        hp.FallIntoVoid();
        Assert.True(hp.IsDead);
    }

    [Fact]
    public void Spawn_invulnerability_lasts_two_seconds_or_until_the_player_acts()
    {
        var hp = new PlayerHealth(_cfg);
        hp.FallIntoVoid();
        hp.Tick(5f);
        Assert.Equal(0f, hp.ApplyDamage(40, fromTeammate: false));
        hp.Tick(2.1f);
        Assert.Equal(40f, hp.ApplyDamage(40, fromTeammate: false));

        var other = new PlayerHealth(_cfg);
        other.FallIntoVoid();
        other.Tick(5f);
        other.NotifyAction();
        Assert.Equal(40f, other.ApplyDamage(40, fromTeammate: false));
    }

    // ---- Structures ----

    [Theory]
    [InlineData(StructureKind.StoneWall, DamageSource.Mallet, 6)]
    [InlineData(StructureKind.StoneWall, DamageSource.Pickaxe, 7)]
    [InlineData(StructureKind.Plank, DamageSource.Pickaxe, 2)]
    [InlineData(StructureKind.StoneWall, DamageSource.Bomb, 1)]
    [InlineData(StructureKind.TeamDoor, DamageSource.Mallet, 3)]
    [InlineData(StructureKind.Plank, DamageSource.Hand, 10)]
    [InlineData(StructureKind.Trampoline, DamageSource.Arrow, 3)]
    [InlineData(StructureKind.GlassBell, DamageSource.Mallet, 4)]
    [InlineData(StructureKind.Plank, DamageSource.BowlingBall, 1)]
    public void Hits_to_destroy_match_the_gdd(StructureKind kind, DamageSource source, int expectedHits)
    {
        var piece = new StructureHealth(_cfg, kind);
        int hits = 0;
        while (!piece.IsDestroyed) { piece.ApplyHit(source); hits++; }
        Assert.Equal(expectedHits, hits);
    }

    [Fact]
    public void Destroyed_is_reported_once()
    {
        var piece = new StructureHealth(_cfg, StructureKind.Plank);
        Assert.True(piece.ApplyHit(DamageSource.Mallet));
        Assert.False(piece.ApplyHit(DamageSource.Mallet));
    }

    // ---- Placement ----

    private static readonly FlatVector[] Protected = { new(-50f, -9f), new(-50f, 9f), new(-40f, 12f) };

    private PlacementResult Place(FlatVector at, float height = 1f, int pieces = 0, bool prep = false, bool ownBase = true)
        => PlacementRules.Check(_cfg, at, height, pieces, prep, ownBase, Protected);

    [Fact]
    public void Can_build_anywhere_else_including_enemy_side()
    {
        Assert.Equal(PlacementResult.Ok, Place(new FlatVector(55f, 2f), ownBase: false));
    }

    [Fact]
    public void Cannot_build_near_spawn_shop_or_launch_pad()
    {
        Assert.Equal(PlacementResult.TooCloseToProtectedPoint, Place(new FlatVector(-50f, -7f)));
        Assert.Equal(PlacementResult.TooCloseToProtectedPoint, Place(new FlatVector(-41f, 11f)));
        Assert.Equal(PlacementResult.Ok, Place(new FlatVector(-50f, -5.9f)));
    }

    [Fact]
    public void Height_and_piece_limits()
    {
        Assert.Equal(PlacementResult.TooHigh, Place(new FlatVector(0f, 0f), height: 12.5f));
        Assert.Equal(PlacementResult.TeamPieceLimitReached, Place(new FlatVector(0f, 0f), pieces: 150));
        Assert.Equal(PlacementResult.Ok, Place(new FlatVector(0f, 0f), pieces: 149));
    }

    [Fact]
    public void Preparation_limits_building_to_the_own_base()
    {
        Assert.Equal(PlacementResult.OutsideOwnBaseDuringPreparation, Place(new FlatVector(-25f, 0f), prep: true, ownBase: false));
        Assert.Equal(PlacementResult.Ok, Place(new FlatVector(-56f, 0f), prep: true, ownBase: true));
    }
}
