using BustWars.Core.Combat;
using BustWars.Core.Config;
using BustWars.Core.Math;
using BustWars.Core.Player;

namespace BustWars.Core.Tests;

/// <summary>Knockback on players (GDD section 6): a hit of "N m" lands the target about N m away, every time.</summary>
public class KnockbackTests
{
    private const float Dt = 1f / 240f;
    private readonly BalanceConfig _cfg = TestConfig.Load();

    private (float distance, float time) FlyFlat(LaunchVelocity v, MovementInput input)
    {
        var m = new MovementModel(_cfg);
        m.ReportCollisions(true, false, FlatVector.Zero);
        m.StartKnockback(v);
        float x = 0f, z = 0f, y = 0f, t = 0f;
        while (t < 5f)
        {
            m.Tick(input, Dt);
            x += m.HorizontalVelocity.X * Dt;
            z += m.HorizontalVelocity.Z * Dt;
            y += m.VerticalVelocity * Dt;
            t += Dt;
            bool grounded = y <= 0f && t > 0.02f;
            if (grounded) y = 0f;
            m.ReportCollisions(grounded, false, m.HorizontalVelocity);
            if (grounded) break;
        }
        return (new FlatVector(x, z).Magnitude, t);
    }

    [Theory]
    [InlineData(2f)]
    [InlineData(6f)]
    [InlineData(12f)]
    public void Lands_at_the_knockback_distance(float meters)
    {
        var v = Knockback.Velocity(new FlatVector(1f, 1f), meters, _cfg.combat.knockbackAngleDeg, _cfg.movement.gravity);
        var r = FlyFlat(v, new MovementInput { CanStand = true });
        Assert.Equal(meters, r.distance, 0.15f);
    }

    [Fact]
    public void The_target_cannot_steer_out_of_a_hit()
    {
        var v = Knockback.Velocity(new FlatVector(1f, 0f), 6f, _cfg.combat.knockbackAngleDeg, _cfg.movement.gravity);
        var steer = new MovementInput { WishDirection = new FlatVector(-1f, 0f), SprintHeld = true, JumpPressed = true, CanStand = true };
        Assert.Equal(6f, FlyFlat(v, steer).distance, 0.15f);
    }

    [Fact]
    public void A_new_hit_replaces_the_current_flight()
    {
        var m = new MovementModel(_cfg);
        m.StartKnockback(Knockback.Velocity(new FlatVector(1f, 0f), 6f, 30f, _cfg.movement.gravity));
        m.StartKnockback(Knockback.Velocity(new FlatVector(0f, 1f), 6f, 30f, _cfg.movement.gravity));
        Assert.True(m.Launched);
        Assert.Equal(0f, m.HorizontalVelocity.X, 1e-4f);
        Assert.True(m.HorizontalVelocity.Z > 0f);
    }

    [Fact]
    public void No_distance_or_no_direction_means_no_push()
    {
        Assert.Equal(0f, Knockback.Velocity(new FlatVector(1f, 0f), 0f, 30f, 22f).Vertical);
        Assert.Equal(0f, Knockback.Velocity(FlatVector.Zero, 5f, 30f, 22f).Vertical);
        var m = new MovementModel(_cfg);
        m.StartKnockback(new LaunchVelocity(FlatVector.Zero, 0f));
        Assert.False(m.Launched);
    }
}
