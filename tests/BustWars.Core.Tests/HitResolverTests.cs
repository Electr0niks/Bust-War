using BustWars.Core.Combat;
using BustWars.Core.Config;

namespace BustWars.Core.Tests;

public class HitResolverTests
{
    private readonly BalanceConfig _cfg = TestConfig.Load();

    [Fact]
    public void Headshot_multiplies_damage_but_not_knockback()
    {
        var body = HitResolver.Melee(_cfg, _cfg.weapons.bat, HitZone.Body, 0f, 0f);
        var head = HitResolver.Melee(_cfg, _cfg.weapons.bat, HitZone.Head, 0f, 0f);
        Assert.Equal(15f, body.Damage, 0.001f);
        Assert.Equal(22.5f, head.Damage, 0.001f);
        Assert.Equal(body.KnockbackM, head.KnockbackM, 0.001f);
    }

    [Fact]
    public void Walking_gives_no_momentum_and_sprinting_gives_the_full_bonus()
    {
        Assert.Equal(1f, HitResolver.MomentumFactor(_cfg, 6f, 0f), 0.001f);
        Assert.Equal(1.3f, HitResolver.MomentumFactor(_cfg, 9f, 0f), 0.001f);
        Assert.Equal(1.3f, HitResolver.MomentumFactor(_cfg, 20f, 0f), 0.001f); // capped
    }

    [Fact]
    public void Falling_adds_momentum_but_rising_does_not()
    {
        float falling = HitResolver.MomentumFactor(_cfg, 6f, -4.85f);
        float rising = HitResolver.MomentumFactor(_cfg, 6f, 4.85f);
        Assert.True(falling > 1.1f && falling < 1.25f);
        Assert.Equal(1f, rising, 0.001f);
    }

    [Fact]
    public void Sprint_mallet_hit_pushes_thirty_percent_further()
    {
        var hit = HitResolver.Melee(_cfg, _cfg.weapons.mallet, HitZone.Body, 9f, 0f);
        Assert.Equal(10.4f, hit.KnockbackM, 0.001f);
    }

    [Fact]
    public void Same_hit_always_gives_same_result()
    {
        var a = HitResolver.Arrow(_cfg, 0.5f, HitZone.Head);
        var b = HitResolver.Arrow(_cfg, 0.5f, HitZone.Head);
        Assert.Equal(a.Damage, b.Damage);
        Assert.Equal(37.5f, a.Damage, 0.001f); // (15 + 20 * 0.5) * 1.5
    }

    [Fact]
    public void Full_charge_headshot_arrow_is_strong_but_does_not_one_shot()
    {
        var hit = HitResolver.Arrow(_cfg, 1f, HitZone.Head);
        Assert.Equal(52.5f, hit.Damage, 0.001f);
        Assert.True(hit.Damage < _cfg.player.maxHp);
    }
}
