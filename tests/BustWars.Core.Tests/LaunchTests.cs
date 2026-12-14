using BustWars.Core.Config;
using BustWars.Core.Math;
using BustWars.Core.Player;

namespace BustWars.Core.Tests;

/// <summary>Launch pads (GDD section 10, docs/MAP.md): a ~2 s bell-shaped flight onto the central island.</summary>
public class LaunchTests
{
    private const float Dt = 1f / 240f;
    private readonly BalanceConfig _cfg = TestConfig.Load();

    // Blue pad and its landing spot, from docs/MAP.md.
    private static readonly FlatVector PadXZ = new FlatVector(-40f, 12f);
    private static readonly FlatVector TargetXZ = new FlatVector(-6f, 6f);
    private const float PadY = 0f, TargetY = 2f;

    private LaunchVelocity Solve() =>
        LaunchArc.Solve(PadXZ, PadY, TargetXZ, TargetY, _cfg.arena.launchFlightSec, _cfg.movement.gravity);

    /// <summary>Flies the model with a floor at targetY once past the pad; returns time, landing point, apex.</summary>
    private (float time, float x, float z, float apex, bool landed) Fly(MovementModel m, MovementInput input, float maxSec = 5f)
    {
        float x = PadXZ.X, z = PadXZ.Z, y = PadY, apex = y, t = 0f;
        while (t < maxSec)
        {
            m.Tick(input, Dt);
            x += m.HorizontalVelocity.X * Dt;
            z += m.HorizontalVelocity.Z * Dt;
            y += m.VerticalVelocity * Dt;
            t += Dt;
            if (y > apex) apex = y;
            bool grounded = t > 0.5f && y <= TargetY;
            if (grounded) y = TargetY;
            m.ReportCollisions(grounded, false, m.HorizontalVelocity);
            if (grounded) return (t, x, z, apex, true);
        }
        return (t, x, z, apex, false);
    }

    private static MovementModel GroundedModel(BalanceConfig cfg)
    {
        var m = new MovementModel(cfg);
        m.ReportCollisions(true, false, FlatVector.Zero);
        return m;
    }

    [Fact]
    public void Flight_takes_about_two_seconds_and_lands_on_the_target()
    {
        var m = GroundedModel(_cfg);
        Assert.True(m.StartLaunch(Solve()));
        var r = Fly(m, new MovementInput { CanStand = true });

        Assert.True(r.landed);
        Assert.InRange(r.time, 1.8f, 2.2f);
        Assert.Equal(TargetXZ.X, r.x, 0.3f);
        Assert.Equal(TargetXZ.Z, r.z, 0.3f);
    }

    [Fact]
    public void Arc_is_a_bell_not_a_flat_shot()
    {
        float apex = LaunchArc.ApexHeight(Solve(), _cfg.movement.gravity);
        Assert.InRange(apex, 6f, 20f);
    }

    [Fact]
    public void Inputs_are_ignored_during_the_flight()
    {
        var steer = new MovementInput
        {
            WishDirection = new FlatVector(0f, -1f), SprintHeld = true, JumpPressed = true, CrouchHeld = true, CanStand = true,
        };
        var m = GroundedModel(_cfg);
        m.StartLaunch(Solve());
        var r = Fly(m, steer);

        Assert.Equal(TargetXZ.X, r.x, 0.3f);
        Assert.Equal(TargetXZ.Z, r.z, 0.3f);
    }

    [Fact]
    public void Landing_gives_control_back_and_stops_the_flight_speed()
    {
        var m = GroundedModel(_cfg);
        m.StartLaunch(Solve());
        Fly(m, new MovementInput { CanStand = true });

        Assert.False(m.Launched);
        Assert.True(m.Grounded);
        Assert.Equal(0f, m.HorizontalVelocity.Magnitude);
        Assert.True(m.LandedThisTick);
    }

    [Fact]
    public void A_pad_cannot_relaunch_a_player_already_flying()
    {
        var m = GroundedModel(_cfg);
        Assert.True(m.StartLaunch(Solve()));
        Assert.False(m.StartLaunch(Solve()));
    }

    [Fact]
    public void Respawn_during_a_flight_cancels_it()
    {
        var m = GroundedModel(_cfg);
        m.StartLaunch(Solve());
        m.Tick(new MovementInput { CanStand = true }, Dt);
        m.Stop();
        Assert.False(m.Launched);
        Assert.Equal(0f, m.HorizontalVelocity.Magnitude);
    }
}
