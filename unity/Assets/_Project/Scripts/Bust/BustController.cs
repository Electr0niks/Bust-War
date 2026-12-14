using System;
using BustWars.Core.Bust;
using BustWars.Core.Config;
using BustWars.Core.Math;
using BustWars.Game.Audio;
using BustWars.Game.Config;
using BustWars.Game.Feel;
using BustWars.Game.Inventory;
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

        private BalanceConfig _balance;
        private BustTilt _tilt;
        private Rigidbody _body;
        private Vector3 _homePosition;
        private Quaternion _homeRotation;
        private Quaternion _shownLean = Quaternion.identity;

        public float Angle => _tilt?.Angle ?? 0f;
        public float FallAngle => _balance?.bust.fallAngleDeg ?? 35f;
        public bool HasFallen => _tilt != null && _tilt.HasFallen;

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
        }

        /// <summary>A hit pushing the bust along a flat direction (from the attacker toward the bust).</summary>
        public BustHitResult ApplyHit(BustHitKind kind, Vector3 direction, Vector3 point)
        {
            if (_tilt.HasFallen) return BustHitResult.Ignored;
            BustHitResult result = _tilt.ApplyHit(kind, new FlatVector(direction.x, direction.z));
            if (result == BustHitResult.Ignored) return result;

            SfxPlayer.PlayAt(Sfx.Bonk, point);
            ImpactFx.Emit(Fx.Chips, point, 10, new Color(0.93f, 0.92f, 0.88f));
            Hit?.Invoke(result, point);
            if (result == BustHitResult.Fallen) Fall();
            else GameFeel.Light();
            return result;
        }

        // A thrown object hitting any part fast enough (bust.minHitSpeed) is a light hit, pushed from the
        // impact point toward the bust's center. One object rattling against the bust only counts once.
        private void OnCollisionEnter(Collision collision)
        {
            if (collision.rigidbody == null) return;
            var item = collision.rigidbody.GetComponent<WorldItem>();
            if (item == null || collision.relativeVelocity.magnitude < _balance.bust.minHitSpeed) return;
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
        public void Push(float deltaSec) => _tilt.ApplyPush(deltaSec);

        /// <summary>Debug (F6): stands the bust back up, untilted.</summary>
        public void ResetBust()
        {
            _tilt = new BustTilt(_balance);
            _body.isKinematic = true;
            _body.position = _homePosition;
            _body.rotation = _homeRotation;
            transform.SetPositionAndRotation(_homePosition, _homeRotation);
            _shownLean = Quaternion.identity;
            WasReset?.Invoke();
        }

        private void FixedUpdate()
        {
            if (_tilt.HasFallen) return;
            _tilt.Tick(Time.fixedDeltaTime);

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

            SfxPlayer.PlayAt(Sfx.Crash, transform.position);
            SfxPlayer.Play2D(Sfx.Jingle, 0.8f);
            ImpactFx.Emit(Fx.Dust, transform.position + Vector3.up, 30, new Color(0.9f, 0.88f, 0.82f, 0.7f));
            GameFeel.Heavy();
            Fallen?.Invoke();
        }
    }
}
