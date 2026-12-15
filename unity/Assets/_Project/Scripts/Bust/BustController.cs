using System;
using BustWars.Core.Bust;
using BustWars.Core.Config;
using BustWars.Core.Math;
using BustWars.Game.Audio;
using BustWars.Game.Config;
using BustWars.Game.Feel;
using BustWars.Game.Inventory;
using BustWars.Game.Network;
using UnityEngine;

namespace BustWars.Game.Bust
{
    /// <summary>
    /// M1 steps 8 and 9: one team's bust. Rules live in Core.Bust.BustTilt (tilt per hit, push back,
    /// recovery after 20 s, fall at 35°); this script shows the lean and turns the bust into a falling
    /// rigidbody when it goes over. The pivot sits at the base of the bust, on top of the pedestal.
    /// </summary>
    [RequireComponent(typeof(Rigidbody))]
    public sealed class BustController : MonoBehaviour
    {
        private const float SameObjectCooldownSec = 0.5f;

        [SerializeField] private float leanSmoothing = 14f;
        [SerializeField] private float fallPushSpeed = 3f;

        private WorldItem _lastItem;
        private float _lastItemTime;
        private bool _fallShown;

        private BalanceConfig _balance;
        private BustTilt _tilt;
        private Rigidbody _body;
        private Vector3 _homePosition;
        private Quaternion _homeRotation;
        private Quaternion _shownLean = Quaternion.identity;

        private NetworkBust _net;

        // Online clients show what the host publishes; offline and on the host, the rules answer.
        private bool ShowsHostState => _net != null && !Net.HasAuthority;
        public float Angle => ShowsHostState ? _net.Angle : _tilt?.Angle ?? 0f;
        public float FallAngle => _balance?.bust.fallAngleDeg ?? 35f;
        public bool HasFallen => ShowsHostState ? _net.Fallen : _tilt != null && _tilt.HasFallen;

        /// <summary>A hit changed the tilt: result and world point.</summary>
        public event Action<BustHitResult, Vector3> Hit;
        public event Action Fallen;
        public event Action WasReset;

        private void Awake()
        {
            _balance = BalanceLoader.Current;
            if (_balance == null) { enabled = false; return; }
            _body = GetComponent<Rigidbody>();
            _body.isKinematic = true;
            _body.interpolation = RigidbodyInterpolation.Interpolate;
            _homePosition = transform.position;
            _homeRotation = transform.rotation;
            _tilt = new BustTilt(_balance);
            _net = GetComponent<NetworkBust>();
        }

        /// <summary>A hit pushing the bust along a flat direction (from the attacker toward the bust). Rules only run offline or on the host.</summary>
        public BustHitResult ApplyHit(BustHitKind kind, Vector3 direction, Vector3 point)
        {
            if (!Net.HasAuthority || _tilt.HasFallen) return BustHitResult.Ignored;
            BustHitResult result = _tilt.ApplyHit(kind, new FlatVector(direction.x, direction.z));
            if (result == BustHitResult.Ignored) return result;

            Publish();
            if (Net.IsOnline && _net != null) _net.AnnounceHit(result, point);
            else PlayHitFeedback(result, point);
            if (result == BustHitResult.Fallen) Fall();
            return result;
        }

        /// <summary>Bonk, marble chips and a small shake, on every machine.</summary>
        public void PlayHitFeedback(BustHitResult result, Vector3 point)
        {
            SfxPlayer.PlayAt(Sfx.Bonk, point);
            ImpactFx.Emit(Fx.Chips, point, 10, new Color(0.93f, 0.92f, 0.88f));
            Hit?.Invoke(result, point);
            if (result != BustHitResult.Fallen) GameFeel.Light();
        }

        private void Publish()
        {
            if (Net.IsOnline && _net != null) _net.Publish(_tilt.Angle, _tilt.HasFallen);
        }

        // A thrown object hitting any part fast enough (bust.minHitSpeed) is a light hit, pushed from the
        // impact point toward the bust's center. One object rattling against the bust only counts once.
        private void OnCollisionEnter(Collision collision)
        {
            if (collision.rigidbody == null || !Net.HasAuthority) return;
            var item = collision.rigidbody.GetComponent<WorldItem>();
            if (item == null || item.ItemId == Core.Inventory.ItemIds.Gold) return; // a coin never tilts a bust
            if (Core.Inventory.ItemIds.IsRare(item.ItemId)) return;          // rare items resolve their own effect
            if (collision.relativeVelocity.magnitude < _balance.bust.minHitSpeed) return;
            if (item == _lastItem && Time.time - _lastItemTime < SameObjectCooldownSec) return;
            _lastItem = item;
            _lastItemTime = Time.time;

            Vector3 point = collision.GetContact(0).point;
            Vector3 dir = transform.position - point;
            dir.y = 0f;
            if (dir.sqrMagnitude < 1e-4f) dir = -collision.relativeVelocity;
            ApplyHit(BustHitKind.Light, dir, point);
        }

        /// <summary>A player leaning on the bust straightens it (only ever reduces the tilt).</summary>
        public void Push(float deltaSec)
        {
            if (!Net.HasAuthority) return;
            _tilt.ApplyPush(deltaSec);
            Publish();
        }

        /// <summary>Rules: the team bought the reinforced pedestal (each hit tilts the bust less, GDD section 8).</summary>
        public void SetReinforced(bool reinforced)
        {
            if (_tilt != null) _tilt.Reinforced = reinforced;
        }

        public bool Reinforced => _tilt != null && _tilt.Reinforced;

        /// <summary>Debug (F6, host or offline): stands the bust back up, untilted.</summary>
        public void ResetBust()
        {
            if (!Net.HasAuthority) return;
            bool reinforced = _tilt.Reinforced; // a team purchase survives the debug reset
            _tilt = new BustTilt(_balance) { Reinforced = reinforced };
            _body.isKinematic = true;
            _body.position = _homePosition;
            _body.rotation = _homeRotation;
            transform.SetPositionAndRotation(_homePosition, _homeRotation);
            _shownLean = Quaternion.identity;
            Publish();
            if (Net.IsOnline && _net != null) _net.AnnounceReset();
            else RaiseReset();
        }

        public void RaiseReset()
        {
            _fallShown = false;
            WasReset?.Invoke();
        }

        private void FixedUpdate()
        {
            // Online clients: the host's NetworkTransform moves the bust.
            if (!Net.HasAuthority || _tilt.HasFallen) return;
            float before = _tilt.Angle;
            _tilt.Tick(Time.fixedDeltaTime);
            if (!Mathf.Approximately(before, _tilt.Angle)) Publish();

            // Lean: rotate around the horizontal axis perpendicular to the tilt direction.
            FlatVector t = _tilt.Tilt;
            Quaternion target = Quaternion.identity;
            if (t.Magnitude > 1e-3f)
            {
                Vector3 dir = new Vector3(t.X, 0f, t.Z).normalized;
                target = Quaternion.AngleAxis(t.Magnitude, Vector3.Cross(Vector3.up, dir));
            }
            _shownLean = Quaternion.Slerp(_shownLean, target, 1f - Mathf.Exp(-Time.fixedDeltaTime * leanSmoothing));
            _body.MoveRotation(_shownLean * _homeRotation);
        }

        private void Fall()
        {
            FlatVector t = _tilt.Tilt;
            Vector3 dir = new Vector3(t.X, 0f, t.Z).normalized;
            _body.rotation = Quaternion.AngleAxis(t.Magnitude, Vector3.Cross(Vector3.up, dir)) * _homeRotation;
            _body.isKinematic = false;
            _body.AddForce(dir * fallPushSpeed, ForceMode.VelocityChange);
            _body.AddTorque(Vector3.Cross(Vector3.up, dir) * 1.5f, ForceMode.VelocityChange);
            if (Net.IsOnline && _net != null) _net.AnnounceFall();
            else PlayFallFeedback();
        }

        /// <summary>
        /// Crash, jingle, dust, a heavy hit-stop and the Fallen event (victory banner), on every machine.
        /// Once per fall: online it can come both from the announcement and from the synced state.
        /// </summary>
        public void PlayFallFeedback()
        {
            if (_fallShown) return;
            _fallShown = true;
            SfxPlayer.PlayAt(Sfx.Crash, transform.position);
            SfxPlayer.Play2D(Sfx.Jingle, 0.8f);
            ImpactFx.Emit(Fx.Dust, transform.position + Vector3.up, 30, new Color(0.9f, 0.88f, 0.82f, 0.7f));
            GameFeel.Heavy();
            Fallen?.Invoke();
        }
    }
}
