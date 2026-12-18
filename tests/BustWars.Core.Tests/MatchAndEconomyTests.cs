using BustWars.Core.Config;
using BustWars.Core.Economy;
using BustWars.Core.Match;

namespace BustWars.Core.Tests;

public class MatchAndEconomyTests
{
    private readonly BalanceConfig _cfg = TestConfig.Load();

    [Theory]
    [InlineData(0f, MatchPhase.Preparation)]
    [InlineData(119f, MatchPhase.Preparation)]
    [InlineData(120f, MatchPhase.Midgame)]
    [InlineData(900f, MatchPhase.Tension)]
    [InlineData(1500f, MatchPhase.SuddenDeath)]
    public void Phases_follow_the_gdd_timings(float elapsed, MatchPhase expected)
    {
        Assert.Equal(expected, new MatchClock(_cfg).PhaseAt(elapsed));
    }

    [Fact]
    public void Tension_speeds_up_generators_and_rare_spawns()
    {
        var clock = new MatchClock(_cfg);
        Assert.Equal(_cfg.economy.prepGenFactor, clock.GeneratorSpeedFactor);
        clock.Tick(600f);
        Assert.Equal(1f, clock.GeneratorSpeedFactor);
        Assert.Equal(90f, clock.RareSpawnIntervalSec);
        clock.Tick(300f);
        Assert.Equal(1.5f, clock.GeneratorSpeedFactor);
        Assert.Equal(60f, clock.RareSpawnIntervalSec);
    }

    [Fact]
    public void First_fall_ends_the_match_and_stops_the_clock()
    {
        var clock = new MatchClock(_cfg);
        clock.Tick(300f);
        Assert.True(clock.EndWithFallOf(Team.Orange));
        Assert.True(clock.IsOver);
        Assert.Equal(Team.Blue, clock.Winner);
        Assert.False(clock.EndWithFallOf(Team.Blue)); // the second bust falling changes nothing
        Assert.Equal(Team.Blue, clock.Winner);
        clock.Tick(60f);
        Assert.Equal(300f, clock.ElapsedSec);
    }

    [Fact]
    public void Preparation_countdown_and_phase_skips()
    {
        var clock = new MatchClock(_cfg);
        clock.Tick(18f);
        Assert.Equal(102f, clock.PreparationLeftSec, 0.001f); // "Préparation 1:42"
        Assert.True(clock.IsPreparation);
        clock.SkipToNextPhase();
        Assert.Equal(MatchPhase.Midgame, clock.Phase);
        Assert.Equal(0f, clock.PreparationLeftSec);
        clock.SkipToNextPhase();
        clock.SkipToNextPhase();
        Assert.True(clock.IsSuddenDeath);
        clock.SkipToNextPhase(); // nothing after sudden death
        Assert.Equal(1500f, clock.ElapsedSec);
    }

    [Fact]
    public void Rematch_restarts_the_preparation()
    {
        var clock = new MatchClock(_cfg);
        clock.Tick(700f);
        clock.EndWithFallOf(Team.Blue);
        clock.Restart();
        Assert.False(clock.IsOver);
        Assert.Equal(MatchPhase.Preparation, clock.Phase);
        Assert.True(clock.EndWithFallOf(Team.Orange)); // a new match can end again
    }

    [Fact]
    public void Clients_follow_the_host_clock()
    {
        var clock = new MatchClock(_cfg);
        clock.Follow(950f, isOver: true, Team.Orange);
        Assert.Equal(MatchPhase.Tension, clock.Phase);
        Assert.True(clock.IsOver);
        Assert.Equal(Team.Orange, clock.Winner);
    }

    [Theory]
    [InlineData(1, 4f)]
    [InlineData(2, 2f)]
    [InlineData(3, 4f / 3f)]
    public void Base_generator_gives_the_same_gold_per_player_in_every_format(int teamSize, float interval)
    {
        Assert.Equal(interval, GoldGenerator.BaseInterval(_cfg, teamSize, upgraded: false), 0.001f);
    }

    [Fact]
    public void Upgraded_base_and_center_generators()
    {
        Assert.Equal(4f / 3f, GoldGenerator.BaseInterval(_cfg, 2, upgraded: true), 0.001f);
        Assert.Equal(4f / 3f, GoldGenerator.ForCenter(_cfg).IntervalSec, 0.001f); // 45 gold per minute
    }

    [Fact]
    public void Generator_spawns_thirty_coins_per_minute_in_2v2()
    {
        GoldGenerator gen = GoldGenerator.ForBase(_cfg, 2, upgraded: false);
        int coins = 0;
        for (int frame = 0; frame < 60 * 60; frame++) coins += gen.Tick(1f / 60f, 1f);
        Assert.InRange(coins, 29, 30); // float accumulation may land just under the last coin
    }
}
