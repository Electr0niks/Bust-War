using BustWars.Core.Config;
using BustWars.Core.Match;

namespace BustWars.Core.Tests;

public class LobbyTests
{
    private readonly BalanceConfig _cfg = TestConfig.Load();

    [Fact]
    public void Newcomers_fill_the_smaller_team()
    {
        Assert.Equal(Team.Blue, LobbyRules.AutoTeam(0, 0));
        Assert.Equal(Team.Orange, LobbyRules.AutoTeam(1, 0));
        Assert.Equal(Team.Blue, LobbyRules.AutoTeam(1, 1));
        Assert.Equal(Team.Blue, LobbyRules.AutoTeam(1, 2));
    }

    [Fact]
    public void Format_limits_the_teams()
    {
        Assert.Equal(2, _cfg.match.defaultTeamSize);
        Assert.Equal(3, LobbyRules.ClampTeamSize(_cfg, 5));
        Assert.Equal(1, LobbyRules.ClampTeamSize(_cfg, 0));
        Assert.True(LobbyRules.CanSwitchTo(1, 2));
        Assert.False(LobbyRules.CanSwitchTo(2, 2));
    }

    [Theory]
    [InlineData(1, 1, 2, true, LaunchCheck.Ok)]
    [InlineData(2, 1, 2, true, LaunchCheck.Ok)]        // uneven teams are allowed within the format
    [InlineData(2, 0, 2, true, LaunchCheck.TeamEmpty)]
    [InlineData(3, 1, 2, true, LaunchCheck.TeamTooBig)]
    [InlineData(1, 1, 1, false, LaunchCheck.NotReady)]
    public void Host_launches_when_teams_fit_and_everyone_is_ready(int blue, int orange, int size, bool ready, LaunchCheck expected)
    {
        Assert.Equal(expected, LobbyRules.CanLaunch(blue, orange, size, ready));
    }

    [Fact]
    public void Shuffled_teams_stay_even()
    {
        var random = new System.Random(7);
        for (int players = 2; players <= 6; players++)
        {
            Team[] teams = LobbyRules.Shuffle(players, random);
            int blue = 0;
            foreach (Team t in teams) if (t == Team.Blue) blue++;
            Assert.InRange(blue * 2 - players, -1, 1);
        }
    }
}

public class TrainingTests
{
    private readonly BalanceConfig _cfg = TestConfig.Load();

    [Fact]
    public void Training_shop_is_free_with_the_same_articles()
    {
        var paid = BustWars.Core.Economy.Shop.Articles(_cfg);
        var free = BustWars.Core.Economy.Shop.Articles(_cfg, free: true);
        Assert.Equal(paid.Count, free.Count);
        for (int i = 0; i < paid.Count; i++)
        {
            Assert.Equal(paid[i].Id, free[i].Id);
            Assert.Equal(paid[i].Count, free[i].Count);
            Assert.Equal(0, free[i].Price);
        }
        Assert.True(_cfg.match.trainingBustResetSec > 0f);
    }
}
