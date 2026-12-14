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
        clock.Tick(600f);
        Assert.Equal(1f, clock.GeneratorSpeedFactor);
        Assert.Equal(90f, clock.RareSpawnIntervalSec);
        clock.Tick(300f);
        Assert.Equal(1.5f, clock.GeneratorSpeedFactor);
        Assert.Equal(60f, clock.RareSpawnIntervalSec);
    }

    [Theory]
    [InlineData(1, 6f)]
    [InlineData(2, 3f)]
    [InlineData(3, 2f)]
    public void Base_generator_gives_the_same_gold_per_player_in_every_format(int teamSize, float interval)
    {
        Assert.Equal(interval, GoldGenerator.BaseInterval(_cfg, teamSize, upgraded: false), 0.001f);
    }

    [Fact]
    public void Upgraded_base_and_center_generators()
    {
        Assert.Equal(2f, GoldGenerator.BaseInterval(_cfg, 2, upgraded: true), 0.001f);
        Assert.Equal(2f, GoldGenerator.ForCenter(_cfg).IntervalSec, 0.001f); // 30 gold per minute
    }

    [Fact]
    public void Generator_spawns_twenty_coins_per_minute_in_2v2()
    {
        GoldGenerator gen = GoldGenerator.ForBase(_cfg, 2, upgraded: false);
        int coins = 0;
        for (int frame = 0; frame < 60 * 60; frame++) coins += gen.Tick(1f / 60f, 1f);
        Assert.InRange(coins, 19, 20); // float accumulation may land just under the last coin
    }
}
