using System.Text.Json;
using BustWars.Core.Config;
using BustWars.Core.Localization;
using BustWars.Core.Match;

namespace BustWars.Core.Tests;

public class TimelineMarkersTests
{
    [Fact]
    public void Bust_moments_are_marked_for_everyone_and_the_fall_and_net_are_featured()
    {
        Assert.True(TimelineMarkers.TryFor(MomentKind.BustFell, false, false, Team.Orange, out var fell));
        Assert.True(fell.Featured);
        Assert.Equal("marker.bustFell.Orange", fell.TitleKey);
        Assert.True(TimelineMarkers.TryFor(MomentKind.SafetyNetSaved, false, false, Team.Blue, out var net));
        Assert.True(net.Featured);
        Assert.True(TimelineMarkers.TryFor(MomentKind.BustAlarm, false, false, Team.Blue, out var alarm));
        Assert.False(alarm.Featured);
    }

    [Fact]
    public void Player_moments_are_marked_only_for_the_players_involved()
    {
        Assert.False(TimelineMarkers.TryFor(MomentKind.VoidFall, false, false, Team.Blue, out _));
        Assert.True(TimelineMarkers.TryFor(MomentKind.VoidFall, true, false, Team.Blue, out var pushed));
        Assert.Equal("marker.sentToVoid", pushed.TitleKey);
        Assert.True(TimelineMarkers.TryFor(MomentKind.VoidFall, false, true, Team.Blue, out var fell));
        Assert.Equal("marker.fellIntoVoid", fell.TitleKey);
        Assert.True(TimelineMarkers.TryFor(MomentKind.Swap, false, true, Team.Blue, out _));
        Assert.False(TimelineMarkers.TryFor(MomentKind.Swap, false, false, Team.Blue, out _));
        Assert.True(TimelineMarkers.TryFor(MomentKind.MagnetGold, true, false, Team.Blue, out _));
        Assert.False(TimelineMarkers.TryFor(MomentKind.MagnetGold, false, true, Team.Blue, out _));
    }

    [Fact]
    public void Every_marker_has_a_text_a_steam_icon_and_a_valid_priority()
    {
        foreach (string lang in new[] { "fr", "en" })
        {
            string path = Path.Combine(AppContext.BaseDirectory, "Localization", lang + ".json");
            var file = JsonSerializer.Deserialize<LanguageFile>(File.ReadAllText(path), new JsonSerializerOptions { IncludeFields = true })!;
            var keys = file.entries.Select(e => e.key).ToHashSet();
            foreach (MomentKind kind in Enum.GetValues<MomentKind>())
            foreach (Team team in Enum.GetValues<Team>())
            foreach (var (actor, target) in new[] { (true, false), (false, true) })
            {
                if (!TimelineMarkers.TryFor(kind, actor, target, team, out var m)) continue;
                Assert.True(keys.Contains(m.TitleKey), $"{lang}: {m.TitleKey}");
                Assert.StartsWith("steam_", m.Icon);
                Assert.InRange(m.Priority, 0u, 1000u);
            }
        }
    }

    [Fact]
    public void The_alarm_is_the_terrified_mood_angle()
    {
        BalanceConfig cfg = TestConfig.Load();
        Assert.Equal(cfg.bust.moodThresholdsDeg[2], TimelineMarkers.AlarmAngleDeg(cfg.bust));
        Assert.True(TimelineMarkers.AlarmAngleDeg(cfg.bust) < cfg.bust.fallAngleDeg);
    }
}
