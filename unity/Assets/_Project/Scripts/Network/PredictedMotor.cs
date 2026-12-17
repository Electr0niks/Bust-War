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
        // Spectators keep predicting with the last keys they received (one tick ahead at most).
        private ReplicateData _lastTicked;

        private void Awake()
        {
            _motor = GetComponent<PlayerMotor>();
            _input = GetComponent<PlayerInputReader>();
            _look = GetComponent<PlayerLook>();
            SetTickCallbacks(TickCallback.Tick | TickCallback.PostTick);
        }

        private float _autoWalkUntil;

        public override void OnStartNetwork()
        {
            base.OnStartNetwork();
            _motor.DrivenByNetwork = true;
#if UNITY_EDITOR || DEBUG
            string[] args = System.Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length - 1; i++)
                if (args[i] == "-bwautowalk" && float.TryParse(args[i + 1], System.Globalization.NumberStyles.Float,
                        System.Globalization.CultureInfo.InvariantCulture, out float sec))
                    _autoWalkUntil = Time.time + 1f + sec; // after a short settle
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

        protected override void TimeManager_OnPostTick() => CreateReconcile();

        private ReplicateData BuildData()
        {
            if (!IsOwner) return default;
            MoveCommand cmd = _motor.ReadCommand();
#if UNITY_EDITOR || DEBUG
            // Test only: "-bwautowalk 3" walks forward for 3 s after spawning (automated network tests).
            if (_autoWalkUntil > 0f && Time.time < _autoWalkUntil) cmd.Move = Vector2.up;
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
            if (!IsServerStarted && !IsOwner)
            {
                if (state.ContainsTicked()) _lastTicked = data;
                else if (state.IsFuture())
                {
                    if (data.GetTick() - _lastTicked.GetTick() > 1) data = default;
                    else
                    {
                        data = _lastTicked;
                        data.Jump = false; // never guess a jump
                        data.CrouchPressed = false;
                    }
                }
            }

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
