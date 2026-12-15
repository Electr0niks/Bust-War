using BustWars.Core.Config;
using BustWars.Core.Inventory;

namespace BustWars.Core.Tests;

public class ThrowRulesTests
{
    private readonly BalanceConfig _cfg = TestConfig.Load();

    [Fact]
    public void Quick_throw_uses_the_minimum_speed()
    {
        Assert.Equal(_cfg.throwing.minSpeed, ThrowRules.Speed(_cfg.throwing, ThrowRules.ChargeFraction(_cfg.throwing, 0f)));
    }

    [Fact]
    public void Full_charge_reaches_the_maximum_and_never_more()
    {
        float full = ThrowRules.ChargeFraction(_cfg.throwing, _cfg.throwing.chargeSec);
        Assert.Equal(1f, full);
        Assert.Equal(1f, ThrowRules.ChargeFraction(_cfg.throwing, _cfg.throwing.chargeSec * 5f));
        Assert.Equal(_cfg.throwing.maxSpeed, ThrowRules.Speed(_cfg.throwing, 3f));
    }

    [Fact]
    public void Charge_grows_linearly()
    {
        float half = ThrowRules.ChargeFraction(_cfg.throwing, _cfg.throwing.chargeSec * 0.5f);
        Assert.Equal(0.5f, half, 0.001f);
        float mid = (_cfg.throwing.minSpeed + _cfg.throwing.maxSpeed) * 0.5f;
        Assert.Equal(mid, ThrowRules.Speed(_cfg.throwing, half), 0.01f);
    }

    [Fact]
    public void A_full_charge_crate_is_fast_enough_to_ragdoll_a_quick_throw_is_not()
    {
        Assert.True(_cfg.throwing.maxSpeed >= _cfg.combat.ragdollMinHitSpeed);
        Assert.True(_cfg.throwing.minSpeed < _cfg.combat.ragdollMinHitSpeed);
        Assert.True(_cfg.throwing.minSpeed >= _cfg.bust.minHitSpeed); // even a quick throw tilts the bust
    }

    [Theory]
    [InlineData(ItemIds.Crate, true)]
    [InlineData(ItemIds.Plank, true)]
    [InlineData(ItemIds.Brick, true)]
    [InlineData(ItemIds.Bomb, true)]
    [InlineData(ItemIds.SwapBall, true)]
    [InlineData(ItemIds.Gold, false)]
    [InlineData(ItemIds.Bat, false)]
    [InlineData(ItemIds.BowlingBall, false)] // rolled, not thrown
    [InlineData(ItemIds.Magnet, false)]
    [InlineData(null, false)]
    public void Building_objects_bombs_and_swap_balls_are_thrown_by_hand(string? itemId, bool throwable)
    {
        Assert.Equal(throwable, ItemIds.IsThrowable(itemId!));
    }
}
