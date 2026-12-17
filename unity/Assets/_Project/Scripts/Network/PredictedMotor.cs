using BustWars.Core.Player;
using BustWars.Game.Player;
using FishNet.Object;
using FishNet.Object.Prediction;
using FishNet.Transporting;
using FishNet.Utility.Template;
using UnityEngine;

namespace BustWars.Game.Network
{
    /// <summary>
    /// M2 step 3: movement checked by the host, predicted by its owner (GDD section 4: fluid even with
    /// 100 ms of latency). Each network tick the owner sends its keys and moves at once; the host runs the
    /// same PlayerMotor.Simulate with those keys and sends back the true state; the owner rewinds to it and
    /// replays its newer keys. MovementModel is deterministic, so corrections stay rare and small.
    /// </summary>
    [RequireComponent(typeof(PlayerMotor))]
    public sealed class PredictedMotor : TickNetworkBehaviour
    {
        public struct ReplicateData : IReplicateData
        {
            public Vector2 Move;
            public float Yaw;
            public bool Sprint;
            public bool CrouchHeld;
            public bool Jump;
            public bool CrouchPressed;

            private uint _tick;
            public void Dispose() { }
            public uint GetTick() => _tick;
            public void SetTick(uint value) => _tick = value;
        }

        public struct ReconcileData : IReconcileData
        {
            public Vector3 Position;
            public MovementState State;

            private uint _tick;
            public void Dispose() { }
            public uint GetTick() => _tick;
            public void SetTick(uint value) => _tick = value;
        }

        private PlayerMotor _motor;
        private PlayerInputReader _input;
        private PlayerLook _look;
        // One-shot keys pressed during the frames between two ticks.
        private bool _pendingJump;
        private bool _pendingCrouchPress;

        // Host: where the body was on the last ticks, to judge a hit on what the attacker saw.
        private struct Past { public float Time; public Vector3 Feet; public float Height; }
        private readonly Past[] _past = new Past[64];
        private int _pastNext;
        private Vector3 _beforeReconcile;

        private void Awake()
        {
            _motor = GetComponent<PlayerMotor>();
            _input = GetComponent<PlayerInputReader>();
            _look = GetComponent<PlayerLook>();
            SetTickCallbacks(TickCallback.Tick | TickCallback.PostTick);
        }

        private float _autoWalkUntil;
        private float _autoPaceSec; // test only: steps from side to side, changing that often

        public override void OnStartNetwork()
        {
            base.OnStartNetwork();
            _motor.DrivenByNetwork = true;
#if UNITY_EDITOR || DEBUG
            string[] args = System.Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length - 1; i++)
            {
                if (args[i] == "-bwautopace") float.TryParse(args[i + 1], System.Globalization.NumberStyles.Float,
                    System.Globalization.CultureInfo.InvariantCulture, out _autoPaceSec);
                if (args[i] == "-bwautowalk" && float.TryParse(args[i + 1], System.Globalization.NumberStyles.Float,
                        System.Globalization.CultureInfo.InvariantCulture, out float sec))
                    _autoWalkUntil = Time.time + 1f + sec; // after a short settle
            }
#endif
        }

        public override void OnStopNetwork()
        {
            base.OnStopNetwork();
            _motor.DrivenByNetwork = false;
        }

        private void Update()
        {
            if (!IsOwner) return;
            if (_input.JumpPressed) _pendingJump = true;
            if (_input.CrouchPressed) _pendingCrouchPress = true;
        }

        protected override void TimeManager_OnTick() => Replicate(BuildData());

        protected override void TimeManager_OnPostTick()
        {
            CreateReconcile();
            if (!IsServerStarted) return;
            _past[_pastNext] = new Past { Time = Time.time, Feet = transform.position, Height = _motor.Controller.height };
            _pastNext = (_pastNext + 1) % _past.Length;
        }

        /// <summary>Host: was this body within a swing at any moment of the last rewindSec?</summary>
        public bool WasTouchedBy(Vector3 eye, Vector3 dir, float rangeM, float thicknessM, float rewindSec)
        {
            foreach (Past p in _past)
                if (p.Height > 0f && Time.time - p.Time <= rewindSec
                    && Combat.BodySweep.Touches(eye, dir, rangeM, thicknessM, p.Feet, p.Height, _motor.Controller.radius, out _, out _)) return true;
            return false;
        }

        /// <summary>Host: where this body was that long ago (the oldest place known at most).</summary>
        public bool TryPast(float agoSec, out Vector3 feet, out float height)
        {
            float at = Time.time - agoSec, best = float.MaxValue;
            feet = default;
            height = 0f;
            foreach (Past p in _past)
            {
                float off = Mathf.Abs(p.Time - at);
                if (p.Height <= 0f || off >= best) continue;
                best = off;
                feet = p.Feet;
                height = p.Height;
            }
            return height > 0f;
        }

        /// <summary>Owner, not the host: how long ago the other players were where this machine draws them, once a request reaches the host.</summary>
        public float ViewLagSec => IsServerStarted ? 0f : TimeManager.RoundTripTime / 1000f
            + (float)TimeManager.TickDelta * (Config.BalanceLoader.Current.network.playerBufferTicks + Config.BalanceLoader.Current.network.playerDrawTicks);

        public override void OnStartClient()
        {
            base.OnStartClient();
            if (!IsOwner || IsServerStarted) return;
            PredictionManager.OnPreReconcile += BeforeReconcile;
            PredictionManager.OnPostReconcile += AfterReconcile;
        }

        public override void OnStopClient()
        {
            base.OnStopClient();
            PredictionManager.OnPreReconcile -= BeforeReconcile;
            PredictionManager.OnPostReconcile -= AfterReconcile;
        }

        private void BeforeReconcile(uint clientTick, uint serverTick) => _beforeReconcile = transform.position;

        private void AfterReconcile(uint clientTick, uint serverTick)
        {
            if ((transform.position - _beforeReconcile).sqrMagnitude > 0.02f * 0.02f) _motor.NoteCorrection();
        }

        private ReplicateData BuildData()
        {
            if (!IsOwner) return default;
            MoveCommand cmd = _motor.ReadCommand();
#if UNITY_EDITOR || DEBUG
            // Test only: "-bwautowalk 3" walks forward for 3 s after spawning (automated network tests).
            if (_autoWalkUntil > 0f && Time.time < _autoWalkUntil) cmd.Move = Vector2.up;
            if (_autoPaceSec > 0f) cmd.Move = Mathf.Repeat(Time.time, 2f * _autoPaceSec) < _autoPaceSec ? Vector2.left : Vector2.right;
            if (_autoPaceSec > 0f && _motor.Home != null) // comes back when pushed away
            {
                Vector3 back = transform.InverseTransformDirection(_motor.Home.position - transform.position);
                if (Mathf.Abs(back.z) > 0.5f) cmd.Move.y = Mathf.Sign(back.z);
                if (Mathf.Abs(back.x) > 2f) cmd.Move.x = Mathf.Sign(back.x);
            }
#endif
            var data = new ReplicateData
            {
                Move = cmd.Move,
                Yaw = _look.Yaw, // the body still faces the last replayed move here
                Sprint = cmd.Sprint,
                CrouchHeld = cmd.CrouchHeld,
                Jump = _pendingJump,
                CrouchPressed = _pendingCrouchPress,
            };
            _pendingJump = false;
            _pendingCrouchPress = false;
            return data;
        }

        public override void CreateReconcile()
        {
            Reconcile(new ReconcileData { Position = transform.position, State = _motor.Model.GetState() });
        }

        [Replicate]
        private void Replicate(ReplicateData data, ReplicateState state = ReplicateState.Invalid, Channel channel = Channel.Unreliable)
        {
            // Someone else's player only moves on keys really received. FishNet also asks for a guess of the ticks to
            // come (a whole round trip): a knocked body was shown at the end of its flight, a walker in jerks.
            if (!IsServerStarted && !IsOwner && !state.ContainsCreated()) return;

            // The body faces the yaw sent with the keys, on every machine and in every replay.
            if (state.ContainsCreated())
                transform.rotation = Quaternion.Euler(0f, data.Yaw, 0f);

            var cmd = new MoveCommand
            {
                Move = Vector2.ClampMagnitude(data.Move, 1f),
                Sprint = data.Sprint,
                CrouchHeld = data.CrouchHeld,
                Jump = data.Jump,
                CrouchPressed = data.CrouchPressed,
            };
            _motor.Simulate(cmd, (float)TimeManager.TickDelta, replay: state.ContainsReplayed());
        }

        [Reconcile]
        private void Reconcile(ReconcileData data, Channel channel = Channel.Unreliable)
        {
            _motor.ApplyNetworkState(data.Position, data.State);
        }
    }
}
