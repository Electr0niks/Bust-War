using BustWars.Core.Bust;
using BustWars.Core.Config;
using BustWars.Core.Math;

namespace BustWars.Core.Tests;

public class BustTiltTests
{
    private static readonly FlatVector East = new(1f, 0f);
    private static readonly FlatVector West = new(-1f, 0f);
    private static readonly FlatVector North = new(0f, 1f);

    private readonly BalanceConfig _cfg = TestConfig.Load();

    private BustTilt NewBust() => new(_cfg);

    [Fact]
    public void Five_mallet_top_hits_topple_an_undefended_bust()
    {
        BustTilt bust = NewBust();
        for (int i = 0; i < 4; i++) Assert.Equal(BustHitResult.Tilted, bust.ApplyHit(BustHitKind.MalletTop, East));
        Assert.Equal(BustHitResult.Fallen, bust.ApplyHit(BustHitKind.MalletTop, East));
        Assert.True(bust.HasFallen);
    }

    [Fact]
    public void Tilt_follows_the_hit_direction()
    {
        BustTilt bust = NewBust();
        bust.ApplyHit(BustHitKind.MalletTop, North);
        Assert.Equal(0f, bust.Tilt.X, 0.001f);
        Assert.Equal(7f, bust.Tilt.Z, 0.001f);
    }

    [Fact]
    public void A_hit_from_the_opposite_side_reduces_the_tilt()
    {
        BustTilt bust = NewBust();
        bust.ApplyHit(BustHitKind.MalletTop, East);
        bust.ApplyHit(BustHitKind.MalletBase, West);
        Assert.Equal(3f, bust.Angle, 0.001f);
    }

    [Fact]
    public void Hand_hits_do_nothing()
    {
        BustTilt bust = NewBust();
        Assert.Equal(BustHitResult.Ignored, bust.ApplyHit(BustHitKind.Hand, East));
        Assert.Equal(0f, bust.Angle);
    }

    [Fact]
    public void Eighteen_light_hits_are_needed_for_the_m1_criterion()
    {
        BustTilt bust = NewBust();
        int hits = 0;
        while (!bust.HasFallen) { bust.ApplyHit(BustHitKind.Light, East); hits++; }
        Assert.Equal(18, hits);
    }

    [Fact]
    public void Reinforced_pedestal_needs_eight_mallet_hits()
    {
        BustTilt bust = NewBust();
        bust.Reinforced = true;
        int hits = 0;
        while (!bust.HasFallen) { bust.ApplyHit(BustHitKind.MalletTop, East); hits++; }
        Assert.Equal(8, hits);
    }

    [Fact]
    public void Wedge_halves_hits_toward_it_only()
    {
        BustTilt bust = NewBust();
        bust.SetWedges(new[] { East });
        bust.ApplyHit(BustHitKind.MalletTop, East);
        Assert.Equal(3.5f, bust.Angle, 0.001f);

        BustTilt other = NewBust();
        other.SetWedges(new[] { East });
        other.ApplyHit(BustHitKind.MalletTop, North);
        Assert.Equal(7f, other.Angle, 0.001f);
    }

    [Fact]
    public void Two_wedges_on_the_same_side_do_not_stack()
    {
        BustTilt bust = NewBust();
        bust.SetWedges(new[] { East, new FlatVector(1f, 0.1f) });
        bust.ApplyHit(BustHitKind.MalletTop, East);
        Assert.Equal(3.5f, bust.Angle, 0.001f);
    }

    [Fact]
    public void Sudden_death_doubles_and_ignores_the_reinforced_pedestal()
    {
        BustTilt bust = NewBust();
        bust.Reinforced = true;
        bust.SuddenDeath = true;
        bust.ApplyHit(BustHitKind.MalletTop, East);
        Assert.Equal(14f, bust.Angle, 0.001f);
    }

    [Fact]
    public void Safety_net_saves_once_and_resets_to_twenty_degrees()
    {
        BustTilt bust = NewBust();
        bust.HasSafetyNet = true;
        for (int i = 0; i < 4; i++) bust.ApplyHit(BustHitKind.MalletTop, East);
        Assert.Equal(BustHitResult.SafetyNetTriggered, bust.ApplyHit(BustHitKind.MalletTop, East));
        Assert.False(bust.HasFallen);
        Assert.False(bust.HasSafetyNet);
        Assert.Equal(20f, bust.Tilt.X, 0.001f);

        bust.ApplyHit(BustHitKind.MalletTop, East); // 27
        bust.ApplyHit(BustHitKind.MalletTop, East); // 34
        Assert.Equal(BustHitResult.Fallen, bust.ApplyHit(BustHitKind.MalletTop, East));
    }

    [Fact]
    public void Glass_bell_blocks_every_hit()
    {
        BustTilt bust = NewBust();
        bust.GlassBellIntact = true;
        Assert.Equal(BustHitResult.Ignored, bust.ApplyHit(BustHitKind.MalletTop, East));
        Assert.Equal(BustHitResult.Ignored, bust.ApplyExplosion(East, 1f));
        Assert.Equal(0f, bust.Angle);
    }

    [Fact]
    public void Bomb_only_counts_within_range_and_pushes_away()
    {
        BustTilt bust = NewBust();
        Assert.Equal(BustHitResult.Ignored, bust.ApplyExplosion(East, 2.5f));
        Assert.Equal(BustHitResult.Tilted, bust.ApplyExplosion(West, 1.5f));
        Assert.Equal(-12f, bust.Tilt.X, 0.001f);
    }

    [Fact]
    public void Pushing_only_reduces_the_tilt()
    {
        BustTilt bust = NewBust();
        bust.ApplyPush(1f);
        Assert.Equal(0f, bust.Angle);

        bust.ApplyHit(BustHitKind.MalletTop, East);
        bust.ApplyPush(1f);
        Assert.Equal(4f, bust.Angle, 0.001f);
        bust.ApplyPush(10f);
        Assert.Equal(0f, bust.Angle);
    }

    [Fact]
    public void Recovers_one_degree_per_second_after_twenty_quiet_seconds()
    {
        BustTilt bust = NewBust();
        bust.ApplyHit(BustHitKind.MalletTop, East);
        bust.Tick(19f);
        Assert.Equal(7f, bust.Angle, 0.001f);
        bust.Tick(1f);  // reaches 20 s: recovery starts with this tick
        bust.Tick(2f);
        Assert.InRange(bust.Angle, 3.9f, 5.1f);
    }

    [Fact]
    public void No_recovery_in_sudden_death()
    {
        BustTilt bust = NewBust();
        bust.SuddenDeath = true;
        bust.ApplyHit(BustHitKind.MalletBase, East);
        bust.Tick(60f);
        Assert.Equal(8f, bust.Angle, 0.001f);
    }

    [Theory]
    [InlineData(0f, BustMood.Haughty)]
    [InlineData(12f, BustMood.Worried)]
    [InlineData(25f, BustMood.Panicked)]
    [InlineData(33f, BustMood.Terrified)]
    public void Mood_follows_the_angle(float angle, BustMood expected)
    {
        Assert.Equal(expected, BustMoodRules.FromAngle(_cfg.bust, angle, hasFallen: false));
    }
}
