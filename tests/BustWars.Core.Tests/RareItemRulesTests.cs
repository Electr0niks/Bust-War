using BustWars.Core.Bust;
using BustWars.Core.Config;
using BustWars.Core.Inventory;
using BustWars.Core.Math;

namespace BustWars.Core.Tests;

/// <summary>Rare items (GDD sections 6 and 7): what each one does with a click and on the bust.</summary>
public class RareItemRulesTests
{
    private readonly BalanceConfig _cfg = TestConfig.Load();

    [Fact]
    public void A_bomb_next_to_the_bust_tilts_it_by_bomb_deg()
    {
        var tilt = new BustTilt(_cfg);
        tilt.ApplyHit(BustHitKind.Bomb, new FlatVector(1f, 0f));
        Assert.Equal(_cfg.bust.bombDeg, tilt.Angle, 0.001f);
    }

    [Fact]
    public void A_bowling_strike_tilts_the_bust_less_than_a_bomb()
    {
        var tilt = new BustTilt(_cfg);
        tilt.ApplyHit(BustHitKind.BowlingBall, new FlatVector(1f, 0f));
        Assert.Equal(_cfg.rareItems.bowlingBall.bustDeg, tilt.Angle, 0.001f);
        Assert.True(_cfg.rareItems.bowlingBall.bustDeg < _cfg.bust.bombDeg);
    }

    [Theory]
    [InlineData(ItemIds.BowlingBall, true)]
    [InlineData(ItemIds.Magnet, true)]
    [InlineData(ItemIds.Bomb, false)]
    [InlineData(ItemIds.Bat, false)]
    public void Bowling_ball_and_magnet_are_used_with_a_click(string itemId, bool onClick)
    {
        Assert.Equal(onClick, ItemIds.IsUsedOnClick(itemId));
    }

    [Fact]
    public void Every_item_of_the_pool_is_rare_and_a_weapon()
    {
        foreach (string id in _cfg.rareItems.pool)
        {
            Assert.True(ItemIds.IsRare(id));
            Assert.True(ItemIds.IsWeapon(id)); // never stacks, never bought
        }
    }
}
