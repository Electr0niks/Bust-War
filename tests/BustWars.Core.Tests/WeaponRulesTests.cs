using BustWars.Core.Bust;
using BustWars.Core.Combat;
using BustWars.Core.Config;
using BustWars.Core.Inventory;

namespace BustWars.Core.Tests;

/// <summary>Weapons (GDD section 6): stats by item, effect on the bust, bow charge and arrow speed.</summary>
public class WeaponRulesTests
{
    private readonly BalanceConfig _cfg = TestConfig.Load();

    [Theory]
    [InlineData(ItemIds.Pickaxe, 15f, 2f)]
    [InlineData(ItemIds.Bat, 15f, 4f)]
    [InlineData(ItemIds.Mallet, 30f, 8f)]
    [InlineData(ItemIds.Crate, 8f, 1.5f)]   // anything else is a bare hand
    [InlineData(null, 8f, 1.5f)]
    public void Melee_stats_match_the_gdd(string? itemId, float damage, float knockback)
    {
        MeleeWeaponConfig w = WeaponRules.Melee(_cfg, itemId!);
        Assert.Equal(damage, w.damage);
        Assert.Equal(knockback, w.knockbackM);
    }

    [Fact]
    public void Heavier_weapons_have_a_longer_readable_windup_and_reach()
    {
        var w = _cfg.weapons;
        Assert.True(w.mallet.windupSec > w.bat.windupSec);
        Assert.True(w.bat.windupSec > 0f);
        Assert.True(w.mallet.windupSec < w.mallet.cooldownSec);
        Assert.True(w.mallet.rangeM >= w.hand.rangeM);
    }

    [Fact]
    public void Only_heavy_hits_really_move_the_bust_and_the_pickaxe_does_nothing()
    {
        Assert.True(WeaponRules.BustHit(ItemIds.Mallet, true, out var top));
        Assert.Equal(BustHitKind.MalletTop, top);
        Assert.True(WeaponRules.BustHit(ItemIds.Mallet, false, out var low));
        Assert.Equal(BustHitKind.MalletBase, low);
        Assert.True(WeaponRules.BustHit(ItemIds.Bat, true, out var bat));
        Assert.Equal(BustHitKind.Bat, bat);
        Assert.False(WeaponRules.BustHit(ItemIds.Pickaxe, true, out _));
    }

    [Fact]
    public void Bow_charges_in_one_second_and_full_charge_flies_faster()
    {
        Assert.Equal(0f, WeaponRules.BowCharge(_cfg, 0f));
        Assert.Equal(0.5f, WeaponRules.BowCharge(_cfg, _cfg.weapons.bow.chargeSec * 0.5f), 1e-4f);
        Assert.Equal(1f, WeaponRules.BowCharge(_cfg, 5f));
        Assert.True(WeaponRules.ArrowSpeed(_cfg, 1f) > WeaponRules.ArrowSpeed(_cfg, 0f));
    }

    [Fact]
    public void Full_charge_arrow_to_the_head_is_never_lethal_alone()
    {
        HitOutcome hit = HitResolver.Arrow(_cfg, 1f, HitZone.Head);
        Assert.Equal(52.5f, hit.Damage, 1e-3f);
        Assert.True(hit.Damage < _cfg.player.maxHp);
    }
}
