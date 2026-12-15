using System;
using BustWars.Core.Config;
using BustWars.Core.Math;

namespace BustWars.Core.Player
{
    /// <summary>Player intent for one tick, already turned into world space by the caller.</summary>
    public struct MovementInput
    {
        public FlatVector WishDirection; // length 0..1, world space
        public bool MovingForward;       // sprint only works forward
        public bool SprintHeld;
        public bool CrouchHeld;
        public bool CrouchPressed;       // true on the tick the key goes down (starts a slide)
        public bool JumpPressed;         // true on the tick the key goes down
        public bool CanStand;            // false when a ceiling blocks standing up
    }

    /// <summary>
    /// Everything MovementModel remembers between ticks. Plain fields so the network layer can send it
    /// (M2 prediction: the host's state is sent back and the client replays its inputs from it).
    /// </summary>
    public struct MovementState
    {
        public float VelocityX;
        public float VelocityZ;
        public float VerticalVelocity;
        public bool Grounded;
        public bool Crouched;
        public bool Sprinting;
        public bool SprintingLastTick;
        public bool Launched;
        public float SlideRemaining;
        public float TimeSinceGrounded;
        public float JumpBuffer;
    }

    /// <summary>
    /// Velocity rules of the player (GDD section 4, "Vivant" feel). Engine-free and deterministic so the
    /// host, the owning client (prediction) and the browser movement lab all agree. Collisions are not
    /// handled here: the caller moves the body, then reports ground contact and the real displacement.
    /// </summary>
    public sealed class MovementModel
    {
        private readonly MovementConfig _m;
        private float _timeSinceGrounded = float.MaxValue;
        private float _jumpBuffer;
        private bool _sprintingLastTick;

        public MovementModel(BalanceConfig cfg)
        {
            _m = cfg.movement;
        }

        public FlatVector HorizontalVelocity { get; private set; }
        public float VerticalVelocity { get; private set; }
        public bool Grounded { get; private set; }
        public bool Crouched { get; private set; }
        public bool Sprinting { get; private set; }
        public bool Sliding => SlideRemaining > 0f;
        public float SlideRemaining { get; private set; }

        /// <summary>Flying from a launch pad: no control until landing (GDD section 10).</summary>
        public bool Launched { get; private set; }

        /// <summary>Snapshot of the whole state (prediction: what the host sends back).</summary>
        public MovementState GetState() => new MovementState
        {
            VelocityX = HorizontalVelocity.X,
            VelocityZ = HorizontalVelocity.Z,
            VerticalVelocity = VerticalVelocity,
            Grounded = Grounded,
            Crouched = Crouched,
            Sprinting = Sprinting,
            SprintingLastTick = _sprintingLastTick,
            Launched = Launched,
            SlideRemaining = SlideRemaining,
            TimeSinceGrounded = _timeSinceGrounded,
            JumpBuffer = _jumpBuffer,
        };

        /// <summary>Restores a snapshot; the next ticks then behave exactly as they did after it was taken.</summary>
        public void SetState(in MovementState s)
        {
            HorizontalVelocity = new FlatVector(s.VelocityX, s.VelocityZ);
            VerticalVelocity = s.VerticalVelocity;
            Grounded = s.Grounded;
            Crouched = s.Crouched;
            Sprinting = s.Sprinting;
            _sprintingLastTick = s.SprintingLastTick;
            Launched = s.Launched;
            SlideRemaining = s.SlideRemaining;
            _timeSinceGrounded = s.TimeSinceGrounded;
            _jumpBuffer = s.JumpBuffer;
            JumpedThisTick = false;
            SlideStartedThisTick = false;
            LandedThisTick = false;
        }

        // One-tick events for sounds and camera feel.
        public bool JumpedThisTick { get; private set; }
        public bool SlideStartedThisTick { get; private set; }
        public bool LandedThisTick { get; private set; }
        public float LandingSpeed { get; private set; }

        public float JumpVelocity => MathF.Sqrt(2f * _m.gravity * _m.jumpHeightM);

        public void Tick(in MovementInput input, float dt)
        {
            JumpedThisTick = false;
            SlideStartedThisTick = false;
            LandedThisTick = false;
            if (dt <= 0f) return;

            if (Launched)
            {
                // Pure ballistic flight: inputs ignored, constant gravity so the arc lands where it was aimed.
                VerticalVelocity -= _m.gravity * dt;
                return;
            }

            _jumpBuffer = input.JumpPressed ? _m.jumpBufferSec : _jumpBuffer - dt;
            _timeSinceGrounded = Grounded ? 0f : _timeSinceGrounded + dt;

            TryStartSlide(input);

            bool wantCrouch = input.CrouchHeld || Sliding;
            if (wantCrouch) Crouched = true;
            else if (Crouched && input.CanStand) Crouched = false;

            Sprinting = input.SprintHeld && input.MovingForward && !Crouched;
            _sprintingLastTick = Sprinting;

            float speed = Crouched ? _m.crouchSpeed : Sprinting ? _m.sprintSpeed : _m.walkSpeed;
            FlatVector wish = input.WishDirection.Magnitude > 1f ? input.WishDirection.Normalized : input.WishDirection;
            bool hasInput = wish.Magnitude > 1e-4f;

            if (Sliding) UpdateSlide(wish, hasInput, dt);
            else if (Grounded) UpdateGround(wish * speed, hasInput, speed, dt);
            else if (hasInput) UpdateAir(wish, speed, dt);

            TryJump();

            float gravity = _m.gravity * (VerticalVelocity < 0f ? _m.fallMultiplier : 1f);
            VerticalVelocity -= gravity * dt;
        }

        /// <summary>
        /// Teleport (respawn): drops all speed, slide, buffered jump and coyote time. The body is airborne until
        /// the next ground report, so a teleport can never trigger a jump or a landing from the old position.
        /// </summary>
        public void Stop()
        {
            Launched = false;
            HorizontalVelocity = FlatVector.Zero;
            VerticalVelocity = 0f;
            SlideRemaining = 0f;
            Grounded = false;
            Crouched = false;
            Sprinting = false;
            _sprintingLastTick = false;
            _jumpBuffer = 0f;
            _timeSinceGrounded = float.MaxValue;
            JumpedThisTick = false;
            SlideStartedThisTick = false;
            LandedThisTick = false;
        }

        /// <summary>
        /// Launch pad: sets the flight speed (see LaunchArc) and removes control until the player lands.
        /// Ignored while already flying, so standing on a pad never relaunches mid-air.
        /// </summary>
        public bool StartLaunch(LaunchVelocity velocity)
        {
            if (Launched) return false;
            Launched = true;
            HorizontalVelocity = velocity.Horizontal;
            VerticalVelocity = velocity.Vertical;
            Grounded = false;
            Crouched = false;
            Sprinting = false;
            _sprintingLastTick = false;
            SlideRemaining = 0f;
            _jumpBuffer = 0f;
            _timeSinceGrounded = float.MaxValue;
            return true;
        }

        /// <summary>
        /// A hit sends the player flying (see Combat.Knockback): no control until landing, like a launch pad,
        /// but a new hit always replaces the current flight. A zero velocity does nothing.
        /// </summary>
        public void StartKnockback(LaunchVelocity velocity)
        {
            if (velocity.Vertical <= 0f && velocity.Horizontal.Magnitude <= 0f) return;
            Launched = false;
            StartLaunch(velocity);
        }

        /// <summary>Called after the body moved: ground contact, ceiling hit and the real horizontal speed.</summary>
        public void ReportCollisions(bool grounded, bool hitCeiling, FlatVector actualHorizontalVelocity)
        {
            if (hitCeiling && VerticalVelocity > 0f) VerticalVelocity = 0f;

            if (grounded && VerticalVelocity <= 0f)
            {
                if (!Grounded)
                {
                    LandedThisTick = true;
                    LandingSpeed = -VerticalVelocity;
                }
                VerticalVelocity = 0f;
                if (Launched)
                {
                    // Control comes back on landing; the remaining flight speed is dropped (no skid).
                    Launched = false;
                    HorizontalVelocity = FlatVector.Zero;
                }
            }
            Grounded = grounded;
            if (!Grounded && Sliding) SlideRemaining = 0f;

            // Walls take speed away (we slide along them), they never add any.
            if (actualHorizontalVelocity.Magnitude < HorizontalVelocity.Magnitude)
                HorizontalVelocity = actualHorizontalVelocity;
        }

        private void TryStartSlide(in MovementInput input)
        {
            if (!_m.slideEnabled || !input.CrouchPressed || !Grounded || !_sprintingLastTick) return;
            float sp = HorizontalVelocity.Magnitude;
            if (sp < _m.slideStartMinSpeed) return;

            float target = MathF.Max(sp, _m.sprintSpeed) * _m.slideSpeedBoost;
            HorizontalVelocity = HorizontalVelocity * (target / sp);
            SlideRemaining = _m.slideDurationSec;
            SlideStartedThisTick = true;
        }

        private void UpdateSlide(FlatVector wish, bool hasInput, float dt)
        {
            SlideRemaining -= dt;
            float sp = HorizontalVelocity.Magnitude;
            float ns = MathF.Max(0f, sp - _m.slideFriction * dt);
            if (sp > 0f) HorizontalVelocity = HorizontalVelocity * (ns / sp);
            if (hasInput) HorizontalVelocity = Approach(HorizontalVelocity, wish.Normalized * ns, _m.slideSteer * dt);
            if (SlideRemaining <= 0f || ns < _m.slideEndSpeed) SlideRemaining = 0f;
        }

        private void UpdateGround(FlatVector target, bool hasInput, float speed, float dt)
        {
            float t = hasInput ? _m.accelTimeSec : _m.stopTimeSec;
            if (t <= 0f)
            {
                HorizontalVelocity = target;
                return;
            }

            // Linear part: full speed after accelTimeSec, full stop from a sprint after stopTimeSec.
            float rate = (hasInput ? speed : _m.sprintSpeed) / t;
            FlatVector linear = Approach(HorizontalVelocity, target, rate * dt);
            // Smooth part: quick start easing into top speed (95 % after the same time).
            float k = 1f - MathF.Exp(-dt * 3f / t);
            FlatVector smooth = HorizontalVelocity + (target - HorizontalVelocity) * k;

            HorizontalVelocity = linear + (smooth - linear) * _m.accelSmoothness;
        }

        private void UpdateAir(FlatVector wish, float speed, float dt)
        {
            // Air: steer towards the wished direction, never brake by itself, keep momentum.
            float t = MathF.Max(_m.accelTimeSec, 0.05f);
            float current = HorizontalVelocity.Magnitude;
            float target = MathF.Max(speed, current);
            const float airSteerScale = 0.35f; // keeps airControl in a readable 0..1 range
            HorizontalVelocity = Approach(HorizontalVelocity, wish.Normalized * target,
                target / t * _m.airControl * airSteerScale * dt);
        }

        private void TryJump()
        {
            bool canJump = _timeSinceGrounded <= _m.coyoteTimeSec;
            if (_jumpBuffer <= 0f || !canJump || VerticalVelocity > 0.01f) return;

            VerticalVelocity = JumpVelocity;
            Grounded = false;
            _timeSinceGrounded = float.MaxValue;
            _jumpBuffer = 0f;
            SlideRemaining = 0f;
            JumpedThisTick = true;
        }

        private static FlatVector Approach(FlatVector current, FlatVector target, float maxDelta)
        {
            FlatVector delta = target - current;
            float len = delta.Magnitude;
            if (len <= maxDelta || len < 1e-6f) return target;
            return current + delta * (maxDelta / len);
        }
    }
}
