using System;
using System.Collections.Generic;
using BustWars.Core.Config;
using BustWars.Core.Match;
using BustWars.Core.Math;
using BustWars.Core.Player;
using BustWars.Game.Building;
using BustWars.Game.Config;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace BustWars.Game.Player
{
    /// <summary>
    /// Moves the player with a CharacterController. All velocity rules live in Core.MovementModel
    /// (same as the browser movement lab); this script only handles collisions, crouch height,
    /// the "don't fall off a ledge while crouched" guard and the step events used by the camera.
    /// Pivot of the player object = feet.
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    [NoAutoStaticsCleanup] // All is cleared by ResetStatics below.
    public sealed class PlayerMotor : MonoBehaviour
    {
        private static readonly List<PlayerMotor> AllList = new List<PlayerMotor>(8);

        /// <summary>Every player in the scene (team doors let their own team through).</summary>
        public static IReadOnlyList<PlayerMotor> All => AllList;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => AllList.Clear();

        [SerializeField] private PlayerInputReader input;
        [SerializeField] private float standHeight = 1.8f;
        [SerializeField] private float radius = 0.35f;
        [Tooltip("Physics substep: keeps the feel identical at any frame rate.")]
        [SerializeField] private float maxSubstepSec = 1f / 120f;
        [Tooltip("Vertical snaps bigger than this per substep are steps (camera glides over them).")]
        [SerializeField] private float stepSnapThreshold = 0.04f;
        [SerializeField] private LayerMask groundMask = ~0;

        private readonly Collider[] _overlaps = new Collider[8];
        private readonly RaycastHit[] _hits = new RaycastHit[8];
        private CharacterController _cc;
        private MovementConfig _cfg;
        private float _stepDelta;
        private float _deathHeightY = float.NegativeInfinity;
        private float _flightSec;
        private Transform _home;
        private BalanceConfig _balance;
        private Team _team;
        private Structure _slipperyUnder;

        /// <summary>Where the player comes back after a fall (the spawn point it started on).</summary>
        public Transform Home => _home;

        /// <summary>The team of the base the player started in (the same on every machine).</summary>
        public Team Team => _team;
        public CharacterController Controller => _cc;

        public MovementModel Model { get; private set; }
        public float CrouchHeightFactor => _cfg.crouchHeightFactor;
        public Vector3 Velocity => new Vector3(Model.HorizontalVelocity.X, Model.VerticalVelocity, Model.HorizontalVelocity.Z);

        public event Action Jumped;
        public event Action SlideStarted;
        public event Action<float> Landed; // impact speed in m/s
        public event Action LaunchStarted;

        /// <summary>Vertical snap from steps since the last call (the camera smooths it out).</summary>
        public float ConsumeStepDelta()
        {
            float d = _stepDelta;
            _stepDelta = 0f;
            return d;
        }

        private float _correctedUntil;

        /// <summary>The host just moved this player elsewhere (a knockback...): the camera glides there.</summary>
        public void NoteCorrection() => _correctedUntil = Time.time + 0.1f;
        public bool JustCorrected => Time.time < _correctedUntil;

        private void Awake()
        {
            AllList.Add(this); // not OnEnable: the motor of someone else's player stays disabled
            BalanceConfig balance = BalanceLoader.Current;
            if (balance == null)
            {
                Debug.LogError("PlayerMotor: no BalanceLoader in the scene.", this);
                enabled = false;
                return;
            }
            _balance = balance;
            _cfg = balance.movement;
            Model = new MovementModel(balance);
            _deathHeightY = balance.arena.deathHeightY;
            _flightSec = balance.arena.launchFlightSec;
            _knockbackAngleDeg = balance.combat.knockbackAngleDeg;
            SpawnPoint home = SpawnPoint.Nearest(transform.position);
            _home = home != null ? home.transform : null;
            _team = home != null ? home.Team : Team.Blue;

            gameObject.layer = PhysicsLayers.Player;
            groundMask &= ~PhysicsLayers.NotGround;
            _cc = GetComponent<CharacterController>();
            _cc.radius = radius;
            _cc.stepOffset = _cfg.stepHeightM;
            _cc.minMoveDistance = 0f;
            SetHeight(standHeight);
        }

        private void OnDestroy() => AllList.Remove(this);

        /// <summary>M5 lobby: the player's base changes (team choice, shuffled rematch), on every machine.</summary>
        public void SetHome(SpawnPoint home)
        {
            if (home == null) return;
            _home = home.transform;
            _team = home.Team;
        }

        /// <summary>Moves the feet to a point and drops all speed (respawn).</summary>
        public void Teleport(Vector3 feet, Quaternion facing)
        {
            // The CharacterController overrides transform changes while enabled.
            _cc.enabled = false;
            transform.SetPositionAndRotation(feet, facing);
            _cc.enabled = !Frozen;
            Model.Stop();
            SetHeight(standHeight);
            _stepDelta = 0f;
        }

        /// <summary>Launch pad: ballistic flight from the feet to a landing point in a fixed time, no control.</summary>
        public bool Launch(Vector3 landing, float flightSec)
        {
            if (Model.Launched) return false;
            Vector3 p = transform.position;
            LaunchVelocity v = LaunchArc.Solve(new FlatVector(p.x, p.z), p.y, new FlatVector(landing.x, landing.z), landing.y,
                flightSec, _cfg.gravity);
            return Model.StartLaunch(v);
        }

        /// <summary>
        /// A hit sends the player flying horizontally that far (on flat ground), with little control until landing.
        /// Run where the rules run (offline or on the host); online the owner gets it with the next correction.
        /// </summary>
        public void Knockback(Vector3 direction, float distanceM)
        {
            LaunchVelocity v = BustWars.Core.Combat.Knockback.Velocity(new FlatVector(direction.x, direction.z), distanceM,
                _knockbackAngleDeg, _cfg.gravity);
            Model.StartKnockback(v, steerable: true);
        }

        /// <summary>
        /// Dead and waiting to come back: no movement, no gravity, and the body no longer blocks anyone.
        /// </summary>
        public bool Frozen
        {
            get => _frozen;
            set
            {
                _frozen = value;
                if (_cc != null) _cc.enabled = !value;
                if (value) Model.Stop();
            }
        }

        private bool _frozen;
        private float _knockbackAngleDeg = 30f;

        /// <summary>Prediction: puts the body and the movement state back to what the host computed.</summary>
        public void ApplyNetworkState(Vector3 feet, in MovementState state)
        {
            _cc.enabled = false; // the CharacterController overrides transform changes while enabled
            transform.position = feet;
            _cc.enabled = !Frozen;
            Model.SetState(state);
            SetHeight(Model.Crouched ? standHeight * _cfg.crouchHeightFactor : standHeight);
        }

        /// <summary>Set by the hand: no sprint while carrying the bowling ball (part of the command sent to the host).</summary>
        public bool SprintBlocked { get; set; }

        /// <summary>Online: a NetworkBehaviour runs Simulate on network ticks instead of Update (M2 prediction).</summary>
        public bool DrivenByNetwork { get; set; }

        /// <summary>Raised when the simulation sent the player back to spawn after a fall (not during replays).</summary>
        public event Action Respawned;

        /// <summary>The player's keys for one step, read by the local player and sent to the host when online.</summary>
        public MoveCommand ReadCommand() => new MoveCommand
        {
            Move = input.Move,
            Sprint = input.SprintHeld && !SprintBlocked,
            CrouchHeld = input.CrouchHeld,
            Jump = input.JumpPressed,
            CrouchPressed = input.CrouchPressed,
        };

        private void Update()
        {
            if (DrivenByNetwork || Time.deltaTime <= 0f) return;
            Simulate(ReadCommand(), Time.deltaTime, replay: false);
        }

        /// <summary>
        /// One deterministic movement step: velocity rules, collisions, launch pads and falling into the void.
        /// The host and the predicting client run it with the same commands; during a replay
        /// (re-simulating after a correction from the host) no sound or effect is raised.
        /// </summary>
        public void Simulate(in MoveCommand cmd, float dt, bool replay)
        {
            if (Frozen) return;
            int steps = Mathf.Max(1, Mathf.CeilToInt(dt / maxSubstepSec - 1e-4f));
            float h = dt / steps;

            Vector3 wish = transform.forward * cmd.Move.y + transform.right * cmd.Move.x;
            wish = Vector3.ClampMagnitude(wish, 1f);
            var mi = new MovementInput
            {
                WishDirection = new FlatVector(wish.x, wish.z),
                MovingForward = cmd.Move.y > 0.1f,
                SprintHeld = cmd.Sprint,
                CrouchHeld = cmd.CrouchHeld,
            };

            for (int i = 0; i < steps; i++)
            {
                mi.JumpPressed = i == 0 && cmd.Jump;
                mi.CrouchPressed = i == 0 && cmd.CrouchPressed;
                mi.CanStand = CanStand();

                // Defenses (slippery floor, trampoline, fans), inside the simulation so host and client agree.
                DefenseEffect fx = DefenseField.Sample(_balance, transform.position, _cc.height, radius, _team,
                    Model.Grounded && !Model.Launched);
                mi.WishDirection = new FlatVector(wish.x, wish.z) * fx.Control;
                if (!replay)
                {
                    if (fx.Slippery != null && fx.Slippery != _slipperyUnder && fx.Slippery.TryGetComponent(out SlipperyFloor floor))
                        floor.PlaySlide(transform.position);
                    _slipperyUnder = fx.Slippery;
                }

                Model.Tick(mi, h);
                if (fx.Trampoline != null && TryBounce(fx.Trampoline) && !replay && fx.Trampoline.TryGetComponent(out Trampoline pad))
                    pad.OnBounced();
                if (!replay && Model.JumpedThisTick) Jumped?.Invoke();
                if (!replay && Model.SlideStartedThisTick) SlideStarted?.Invoke();

                SetHeight(Model.Crouched ? standHeight * _cfg.crouchHeightFactor : standHeight);
                MoveBody(h, fx.Carry, replay);
                if (!replay && Model.LandedThisTick) Landed?.Invoke(Model.LandingSpeed);
            }

            CheckLaunchPads(replay);
            if (transform.position.y < _deathHeightY && _home != null)
            {
                Teleport(_home.position, Quaternion.Euler(0f, _home.eulerAngles.y, 0f));
                if (!replay) Respawned?.Invoke();
            }
        }

        // Standing in a pad's trigger launches the player (inside the simulation, so host and client agree).
        private void CheckLaunchPads(bool replay)
        {
            if (Model.Launched || Match.MatchDirector.IsPreparation) return; // pads are off until the barrier drops
            Vector3 p = transform.position;
            float r = radius * 0.9f;
            int n = Physics.OverlapCapsuleNonAlloc(p + Vector3.up * r, p + Vector3.up * (_cc.height - r), r,
                _overlaps, ~0, QueryTriggerInteraction.Collide);
            for (int i = 0; i < n; i++)
            {
                if (!_overlaps[i].isTrigger || !_overlaps[i].TryGetComponent(out LaunchPad pad) || pad.Landing == null) continue;
                if (Launch(pad.Landing.position, _flightSec))
                {
                    if (!replay)
                    {
                        LaunchStarted?.Invoke();
                        pad.PlayLaunchFeedback();
                    }
                    return;
                }
            }
        }

        // An enemy trampoline throws the player along its facing (GDD section 9: it sends the attacker back).
        private bool TryBounce(Structure pad)
        {
            if (Model.Launched) return false;
            Vector3 dir = pad.transform.forward;
            LaunchVelocity v = BustWars.Core.Combat.Knockback.Velocity(new FlatVector(dir.x, dir.z),
                _balance.defenses.trampolineKnockbackM, _balance.defenses.trampolineAngleDeg, _cfg.gravity);
            Model.StartKnockback(v);
            return Model.Launched;
        }

        private void MoveBody(float h, Vector3 carry, bool replay)
        {
            Vector3 start = transform.position;
            Vector3 delta = Velocity * h;
            bool wasGrounded = Model.Grounded;

            if (Model.Crouched && !Model.Sliding && wasGrounded) delta = KeepOnLedge(start, delta);

            CollisionFlags flags = _cc.Move(delta);
            bool grounded = (flags & CollisionFlags.Below) != 0;

            // Walking down a step: stay glued to the ground instead of falling off it.
            if (!grounded && wasGrounded && Model.VerticalVelocity <= 0f && GroundDistance(transform.position, _cfg.stepHeightM, out float down))
            {
                _cc.Move(Vector3.down * down);
                grounded = true;
            }

            Vector3 moved = transform.position - start;
            float snap = moved.y - delta.y;
            // Replays climb the same step again: counting it each time shook the camera of the player who joined.
            if (!replay && wasGrounded && grounded && Mathf.Abs(snap) > stepSnapThreshold) _stepDelta += snap;

            Model.ReportCollisions(grounded, (flags & CollisionFlags.Above) != 0, new FlatVector(moved.x / h, moved.z / h));

            // Pushed by a defense: a separate move, so the player's own speed never absorbs the push.
            if (carry.sqrMagnitude > 1e-6f) _cc.Move(carry * h);
        }

        // Crouched players never walk off an edge (GDD section 4); each axis is checked so they slide along it.
        private Vector3 KeepOnLedge(Vector3 start, Vector3 delta)
        {
            if (!HasSupport(start + new Vector3(delta.x, 0f, 0f))) delta.x = 0f;
            if (!HasSupport(start + new Vector3(delta.x, 0f, delta.z))) delta.z = 0f;
            return delta;
        }

        private bool HasSupport(Vector3 feet) => GroundDistance(feet, 0.6f, out _);

        private bool GroundDistance(Vector3 feet, float maxDistance, out float distance)
        {
            float r = radius * 0.95f;
            Vector3 origin = feet + Vector3.up * (r + 0.05f);
            int n = Physics.SphereCastNonAlloc(origin, r, Vector3.down, _hits, maxDistance + 0.05f, groundMask, QueryTriggerInteraction.Ignore);
            distance = float.MaxValue;
            for (int i = 0; i < n; i++)
            {
                if (_hits[i].collider == _cc || _hits[i].distance <= 0f) continue;
                distance = Mathf.Min(distance, Mathf.Max(0f, _hits[i].distance - 0.05f));
            }
            return distance < float.MaxValue;
        }

        private bool CanStand()
        {
            if (!Model.Crouched) return true;
            Vector3 p = transform.position;
            float r = radius * 0.95f;
            int n = Physics.OverlapCapsuleNonAlloc(p + Vector3.up * (r + 0.05f), p + Vector3.up * (standHeight - r), r,
                _overlaps, groundMask, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++)
                if (_overlaps[i] != _cc) return false;
            return true;
        }

        private void SetHeight(float height)
        {
            if (Mathf.Approximately(_cc.height, height)) return;
            _cc.height = height;
            _cc.center = new Vector3(0f, height * 0.5f, 0f);
        }
    }
}
