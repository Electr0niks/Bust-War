using BustWars.Core.Config;
using BustWars.Core.Match;

namespace BustWars.Core.Tests;

public class RareItemsAndTitlesTests
{
    private readonly BalanceConfig _cfg = TestConfig.Load();

    [Fact]
    public void Spawns_one_item_from_the_pool_per_interval()
    {
        var spawner = new RareItemSpawner(_cfg, new Random(42));
        Assert.Null(spawner.Tick(89f, 90f, pedestalFree: true));
        string? item = spawner.Tick(1f, 90f, pedestalFree: true);
        Assert.Contains(item, _cfg.rareItems.pool);
        Assert.Null(spawner.Tick(1f, 90f, pedestalFree: true));
    }

    [Fact]
    public void Waits_while_the_pedestal_is_occupied()
    {
        var spawner = new RareItemSpawner(_cfg, new Random(1));
        Assert.Null(spawner.Tick(500f, 90f, pedestalFree: false));
        Assert.Null(spawner.Tick(10f, 90f, pedestalFree: true));
    }

    [Fact]
    public void Every_pool_item_shows_up_over_time()
    {
        var spawner = new RareItemSpawner(_cfg, new Random(7));
        var seen = new HashSet<string>();
        for (int i = 0; i < 200; i++) seen.Add(spawner.Tick(90f, 90f, pedestalFree: true)!);
        Assert.Equal(_cfg.rareItems.pool.Length, seen.Count);
    }

    private static PlayerMatchStats P(string id) => new() { PlayerId = id, HitsGiven = 20 };

    [Fact]
    public void Finishing_blow_comes_first_and_each_player_gets_at_most_one_title()
    {
        PlayerMatchStats a = P("A"), b = P("B"), c = P("C"), d = P("D");
        a.GaveFinishingBlow = true;
        a.EnemiesKnockedIntoVoid = 9;   // would also win Travel Agent, but already titled
        b.EnemiesKnockedIntoVoid = 3;
        c.VoidFalls = 6;
        d.GoldCollected = 300;

        List<AwardedTitle> titles = EndTitles.Pick(new[] { a, b, c, d }, 4);

        Assert.Equal(EndTitle.FinishingBlow, titles[0].Title);
        Assert.Equal("A", titles[0].PlayerId);
        Assert.Equal(titles.Count, titles.Select(t => t.PlayerId).Distinct().Count());
        Assert.True(titles.Count <= 4);
    }

    [Fact]
    public void No_title_for_a_stat_nobody_has()
    {
        var players = new[] { P("A"), P("B") };
        List<AwardedTitle> titles = EndTitles.Pick(players, 4);
        Assert.DoesNotContain(titles, t => t.Title == EndTitle.Banker);
    }

    [Fact]
    public void Standout_stats_rank_first()
    {
        PlayerMatchStats a = P("A"), b = P("B"), c = P("C"), d = P("D");
        a.PiecesPlaced = 10; b.PiecesPlaced = 10; c.PiecesPlaced = 10; d.PiecesPlaced = 12; // barely ahead
        b.VoidFalls = 8;                                                                      // way ahead
        List<AwardedTitle> titles = EndTitles.Pick(new[] { a, b, c, d }, 1);
        Assert.Equal(EndTitle.SkydiverNoChute, titles[0].Title);
        Assert.Equal("B", titles[0].PlayerId);
    }
}
