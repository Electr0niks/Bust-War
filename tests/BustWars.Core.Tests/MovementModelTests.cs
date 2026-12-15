using BustWars.Core.Config;
using BustWars.Core.Math;
using BustWars.Core.Player;

namespace BustWars.Core.Tests;

/// <summary>
/// Simulates the model on flat ground (y = 0) at 240 Hz, like the browser movement lab,
/// and checks the "Vivant" feel numbers written in GDD section 4.
/// </summary>
public class MovementModelTests
{
    private const float Dt = 1f / 240f;
    private readonly BalanceConfig _cfg = TestConfig.Load();

    private sealed class Sim
    {
        public readonly MovementModel Model;
        public float X, Y, Z;
        public float MaxY;

        public Sim(BalanceConfig cfg)
        {
            Model = new MovementModel(cfg);
            Model.ReportCollisions(true, false, FlatVector.Zero);
        }

        public void Run(float seconds, MovementInput input, float? groundEndsAtZ = null)
        {
            int ticks = (int)System.MathF.Round(seconds / Dt);
            for (int i = 0; i < ticks; i++)
            {
                Model.Tick(input, Dt);
                input.JumpPressed = false;
                input.CrouchPressed = false;
                X += Model.HorizontalVelocity.X * Dt;
                Z += Model.HorizontalVelocity.Z * Dt;
                Y += Model.VerticalVelocity * Dt;
                bool overGround = groundEndsAtZ == null || Z <= groundEndsAtZ;
                bool grounded = overGround && Y <= 0f;
                if (grounded) Y = 0f;
                if (Y > MaxY) MaxY = Y;
                Model.ReportCollisions(grounded, false, Model.HorizontalVelocity);
            }
        }
    }

    private static MovementInput Forward(bool sprint = false) => new MovementInput
    {
        WishDirection = new FlatVector(0f, 1f), MovingForward = true, SprintHeld = sprint, CanStand = true,
    };

    private static MovementInput Idle() => new MovementInput { CanStand = true };

    private float Speed(Sim s) => s.Model.HorizontalVelocity.Magnitude;

    [Fact]
    public void Quick_start_reaches_about_80_percent_in_a_tenth_of_a_second()
    {
        var s = new Sim(_cfg);
        s.Run(0.1f, Forward(sprint: true));
        Assert.InRange(Speed(s) / _cfg.movement.sprintSpeed, 0.75f, 0.85f);
        s.Run(0.1f, Forward(sprint: true));
        Assert.True(Speed(s) / _cfg.movement.sprintSpeed > 0.98f); // 98 % after 0.2 s
    }

    [Fact]
    public void Stops_from_a_sprint_in_about_the_stop_time()
    {
        var s = new Sim(_cfg);
        s.Run(1f, Forward(sprint: true));
        s.Run(_cfg.movement.stopTimeSec, Idle());
        Assert.True(Speed(s) < 0.5f);
        s.Run(0.05f, Idle());
        Assert.Equal(0f, Speed(s), 0.01f);
    }

    [Fact]
    public void Changing_direction_on_the_ground_is_fast()
    {
        var s = new Sim(_cfg);
        s.Run(1f, Forward());
        var back = Forward(); back.WishDirection = new FlatVector(0f, -1f); back.MovingForward = false;
        s.Run(0.2f, back);
        Assert.True(s.Model.HorizontalVelocity.Z < -5f);
    }

    [Fact]
    public void Jump_reaches_the_configured_height()
    {
        var s = new Sim(_cfg);
        var jump = Idle(); jump.JumpPressed = true;
        s.Run(1.5f, jump);
        Assert.Equal(_cfg.movement.jumpHeightM, s.MaxY, 0.03f);
        Assert.True(s.Model.Grounded);
    }

    [Fact]
    public void Sprint_jump_keeps_the_speed_and_goes_about_six_metres()
    {
        var s = new Sim(_cfg);
        s.Run(1f, Forward(sprint: true));
        float z0 = s.Z;
        var jump = Forward(sprint: true); jump.JumpPressed = true;
        s.Run(Dt, jump);
        float t = 0f;
        while (!s.Model.Grounded && t < 2f) { s.Run(Dt, Forward(sprint: true)); t += Dt; }
        Assert.InRange(s.Z - z0, 5.3f, 6.2f);
    }

    [Fact]
    public void Coyote_time_allows_a_jump_just_after_leaving_a_ledge()
    {
        var s = new Sim(_cfg);
        s.Run(1f, Forward(), groundEndsAtZ: 5f); // walks off the ledge at z = 5
        Assert.False(s.Model.Grounded);

        var late = new Sim(_cfg);
        late.Run(0.83f + 0.08f, Forward(), groundEndsAtZ: 5f); // ~0.08 s after the ledge
        var jump = Forward(); jump.JumpPressed = true;
        late.Run(Dt, jump, groundEndsAtZ: 5f);
        Assert.True(late.Model.JumpedThisTick || late.Model.VerticalVelocity > 0f);
    }

    [Fact]
    public void Jump_pressed_just_before_landing_is_remembered()
    {
        var s = new Sim(_cfg);
        var jump = Idle(); jump.JumpPressed = true;
        s.Run(Dt, jump);
        // Fall until ~0.08 s before landing, press jump again, then keep simulating.
        while (s.Model.VerticalVelocity > 0f || s.Y > 0.45f) s.Run(Dt, Idle());
        var again = Idle(); again.JumpPressed = true;
        s.Run(Dt, again);
        s.MaxY = 0f;
        s.Run(0.5f, Idle());
        Assert.True(s.MaxY > 1f);
    }

    [Fact]
    public void Crouching_is_slow_and_cannot_sprint()
    {
        var s = new Sim(_cfg);
        var crouch = Forward(sprint: true); crouch.CrouchHeld = true;
        s.Run(1f, crouch);
        Assert.True(s.Model.Crouched);
        Assert.False(s.Model.Sprinting);
        Assert.Equal(_cfg.movement.crouchSpeed, Speed(s), 0.05f);
    }

    [Fact]
    public void Cannot_stand_up_under_a_ceiling()
    {
        var s = new Sim(_cfg);
        var crouch = Idle(); crouch.CrouchHeld = true;
        s.Run(0.1f, crouch);
        var blocked = Idle(); blocked.CanStand = false;
        s.Run(0.1f, blocked);
        Assert.True(s.Model.Crouched);
        s.Run(0.1f, Idle());
        Assert.False(s.Model.Crouched);
    }

    [Fact]
    public void Air_control_steers_without_braking()
    {
        var s = new Sim(_cfg);
        s.Run(1f, Forward(sprint: true));
        var jump = Forward(sprint: true); jump.JumpPressed = true;
        s.Run(Dt, jump);
        s.Run(0.3f, Idle()); // no keys in the air: momentum is kept
        Assert.Equal(_cfg.movement.sprintSpeed, Speed(s), 0.05f);
        var right = Idle(); right.WishDirection = new FlatVector(1f, 0f);
        s.Run(0.2f, right);
        Assert.True(s.Model.HorizontalVelocity.X > 1f);
    }

    [Fact]
    public void Walls_take_speed_away_but_never_add_any()
    {
        var m = new MovementModel(_cfg);
        m.ReportCollisions(true, false, FlatVector.Zero);
        for (int i = 0; i < 240; i++) { m.Tick(Forward(), Dt); m.ReportCollisions(true, false, m.HorizontalVelocity); }
        m.ReportCollisions(true, false, new FlatVector(0f, 0f)); // blocked by a wall
        Assert.Equal(0f, m.HorizontalVelocity.Magnitude, 0.001f);
        m.ReportCollisions(true, false, new FlatVector(0f, 50f));
        Assert.Equal(0f, m.HorizontalVelocity.Magnitude, 0.001f);
    }

    [Fact]
    public void Landing_reports_the_impact_speed_once()
    {
        var s = new Sim(_cfg);
        var jump = Idle(); jump.JumpPressed = true;
        s.Run(Dt, jump);
        int landings = 0; float impact = 0f;
        for (int i = 0; i < 400; i++)
        {
            s.Run(Dt, Idle());
            if (s.Model.LandedThisTick) { landings++; impact = s.Model.LandingSpeed; }
        }
        Assert.Equal(1, landings);
        Assert.InRange(impact, 7.5f, 8.5f); // sqrt(2 * g * fallMultiplier * jumpHeight)
    }

    [Fact]
    public void Slide_is_off_until_validated()
    {
        Assert.False(_cfg.movement.slideEnabled);
        var s = new Sim(_cfg);
        s.Run(1f, Forward(sprint: true));
        var c = Forward(sprint: true); c.CrouchHeld = true; c.CrouchPressed = true;
        s.Run(Dt, c);
        Assert.False(s.Model.Sliding);
    }

    [Fact]
    public void Slide_keeps_momentum_for_about_six_metres_when_enabled()
    {
        var cfg = TestConfig.Load();
        cfg.movement.slideEnabled = true;
        var s = new Sim(cfg);
        s.Run(1f, Forward(sprint: true));
        float z0 = s.Z;
        var c = Forward(sprint: true); c.CrouchHeld = true; c.CrouchPressed = true;
        s.Run(Dt, c);
        Assert.True(s.Model.Sliding);
        var hold = Forward(sprint: true); hold.CrouchHeld = true;
        s.Run(1f, hold);
        Assert.False(s.Model.Sliding);
        Assert.InRange(s.Z - z0, 6f, 9.5f);
    }

    [Fact]
    public void A_restored_snapshot_replays_exactly_like_the_original()
    {
        // Prediction: the client rewinds to the host's state and replays the same inputs.
        var a = new Sim(_cfg);
        a.Run(0.5f, Forward(sprint: true));
        var j = Forward(sprint: true); j.JumpPressed = true;
        a.Run(Dt, j);
        MovementState snapshot = a.Model.GetState();
        float y = a.Y, z = a.Z;

        var b = new Sim(_cfg);
        b.Model.SetState(snapshot);
        b.Y = y; b.Z = z;

        a.Run(0.4f, Forward(sprint: true));
        b.Run(0.4f, Forward(sprint: true));

        Assert.Equal(a.Z, b.Z, 1e-4f);
        Assert.Equal(a.Y, b.Y, 1e-4f);
        Assert.Equal(a.Model.GetState(), b.Model.GetState());
    }

    [Fact]
    public void Stop_clears_speed_and_buffered_jump_for_a_respawn()
    {
        var s = new Sim(_cfg);
        s.Run(1f, Forward(sprint: true));
        var j = Forward(sprint: true); j.JumpPressed = true;
        s.Run(Dt, j);
        s.Model.Stop();

        Assert.Equal(0f, Speed(s));
        Assert.Equal(0f, s.Model.VerticalVelocity);
        Assert.False(s.Model.Grounded);

        // Jump pressed just before the teleport must not fire on arrival (no buffer, no coyote time).
        s.Model.Tick(new MovementInput { CanStand = true, JumpPressed = false }, Dt);
        Assert.False(s.Model.JumpedThisTick);
        Assert.True(s.Model.VerticalVelocity < 0f);
    }
}
