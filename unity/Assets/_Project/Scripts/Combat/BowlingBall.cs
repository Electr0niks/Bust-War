using System.Collections.Generic;
using BustWars.Core.Bust;
using BustWars.Core.Config;
using BustWars.Game.Bust;
using BustWars.Game.Config;
using BustWars.Game.Inventory;
using BustWars.Game.Network;
using UnityEngine;

namespace BustWars.Game.Combat
{
    /// <summary>
    /// M3 step 4: the giant bowling ball (GDD section 7), rolled from the hand. While it rolls fast it hits each
    /// player once (20 damage, 8 m knockback, teammates only pushed) and a bust once (+6°). It can be picked up
    /// again; it disappears after rareItems.bowlingBall.despawnIdleSec standing still (the void takes it too).
    /// </summary>
    [RequireComponent(typeof(WorldItem))]
    public sealed class BowlingBall : MonoBehaviour
    {
        [SerializeField] private float minHitSpeed = 3f;
        [SerializeField] private float idleSpeed = 0.3f;

        private readonly HashSet<PlayerVitals> _hitPlayers = new HashSet<PlayerVitals>();
        private readonly HashSet<Building.Structure> _hitPieces = new HashSet<Building.Structure>();
        private BalanceConfig _balance;
        private WorldItem _item;
        private bool _rolled;  // sent rolling since it appeared: only then can it vanish when idle
        private bool _rolling; // still moving from the roll: only then does it hurt
        private bool _bustHit;
        private float _idleSince;

        private void Awake()
        {
            _balance = BalanceLoader.Current;
            _item = GetComponent<WorldItem>();
        }

        private void OnEnable()
        {
            _rolled = false;
            _rolling = false;
            _idleSince = Time.time;
        }

        /// <summary>Rules side: sent rolling along the ground by a player.</summary>
        public void Roll(Collider rollerBody, Vector3 velocity)
        {
            _hitPlayers.Clear();
            _hitPieces.Clear();
            _bustHit = false;
            _rolled = true;
            _rolling = true;
            _idleSince = Time.time;
            Vector3 spin = Vector3.Cross(Vector3.up, velocity.normalized) * (velocity.magnitude / 0.4f);
            _item.Throw(rollerBody, velocity, spin);
            PlayerVitals roller = _item.Thrower;
            if (roller != null) _hitPlayers.Add(roller); // never knocks its own roller over
        }

        private void Update()
        {
            if (!_rolled || !Net.HasAuthority || _balance == null || _item.Body == null) return;
            if (_item.Body.linearVelocity.sqrMagnitude > idleSpeed * idleSpeed) { _idleSince = Time.time; return; }
            _rolling = false; // stopped: just a heavy ball now
            if (Time.time - _idleSince >= _balance.rareItems.bowlingBall.despawnIdleSec) Net.Despawn(gameObject);
        }

        private void OnCollisionEnter(Collision collision)
        {
            if (!_rolling || !Net.HasAuthority || _balance == null) return;
            Vector3 v = _item.Body.linearVelocity;
            if (v.magnitude < minHitSpeed && collision.relativeVelocity.magnitude < minHitSpeed) return;
            Vector3 dir = Vector3.ProjectOnPlane(v.sqrMagnitude > 0.01f ? v : -collision.relativeVelocity, Vector3.up).normalized;
            Vector3 point = collision.GetContact(0).point;
            BowlingBallConfig cfg = _balance.rareItems.bowlingBall;

            var player = collision.collider.GetComponentInParent<PlayerVitals>();
            if (player != null)
            {
                if (!_hitPlayers.Add(player)) return;
                player.AuthorityHit(cfg.damage, dir, cfg.knockbackM, _item.Thrower, point);
                RareItemFx.Announce(gameObject, RareFx.Strike, point, point);
                // Bowling pins: it keeps rolling through.
                _item.Body.linearVelocity = v * 0.85f;
                return;
            }
            var piece = collision.collider.GetComponentInParent<Building.Structure>();
            if (piece != null)
            {
                // Each piece once per roll: 10 resistance, enough for a plank (section 7).
                if (_hitPieces.Add(piece)) piece.AuthorityHit(Core.Building.DamageSource.BowlingBall, point, _item.Thrower);
                return;
            }
            var bust = collision.collider.GetComponentInParent<BustController>();
            if (bust != null && !_bustHit)
            {
                _bustHit = true;
                bust.ApplyHit(BustHitKind.BowlingBall, dir, point, _item.Thrower);
                RareItemFx.Announce(gameObject, RareFx.Strike, point, point);
            }
        }
    }
}
