using System.Collections.Generic;
using BustWars.Core.Config;
using BustWars.Core.Inventory;
using BustWars.Game.Audio;
using BustWars.Game.Config;
using BustWars.Game.Feel;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace BustWars.Game.Inventory
{
    /// <summary>
    /// A physical object lying in the world (M1 step 4): crate, plank, brick. It can be picked up (E),
    /// thrown, and it sleeps when still (budget: 150 active objects, docs/QUALITY.md).
    /// </summary>
    [RequireComponent(typeof(Rigidbody))]
    [NoAutoStaticsCleanup] // Active is cleared by ResetStatics below.
    public sealed class WorldItem : MonoBehaviour
    {
        private const float ImpactSoundMinSpeed = 2f;
        private const float ImpactSoundCooldownSec = 0.08f;

        [SerializeField] private string itemId = ItemIds.Crate;
        [SerializeField] private TrailRenderer throwTrail;
        [SerializeField] private float trailMinSpeed = 8f;

        private static readonly List<WorldItem> ActiveItems = new List<WorldItem>(256);

        private Rigidbody _body;
        private float _lastImpactTime = -1f;
        private Collider _ignoredThrower;
        private float _ignoreUntil;

        /// <summary>Every item currently in the world (debug overlay, perf checks).</summary>
        public static IReadOnlyList<WorldItem> Active => ActiveItems;

        public string ItemId => itemId;
        public Rigidbody Body => _body;

        private float _deathHeightY = float.NegativeInfinity;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => ActiveItems.Clear();

        private void Awake()
        {
            _body = GetComponent<Rigidbody>();
            _body.interpolation = RigidbodyInterpolation.Interpolate;
            _body.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;
            BalanceConfig balance = BalanceLoader.Current;
            if (balance != null)
            {
                _body.mass = MassOf(balance.items, itemId);
                _deathHeightY = balance.arena.deathHeightY;
            }
            if (throwTrail != null) throwTrail.emitting = false;
        }

        private void OnEnable() => ActiveItems.Add(this);
        private void OnDisable() => ActiveItems.Remove(this);

        /// <summary>Launch from a hand: velocity and spin, ignoring the thrower's body for a moment.</summary>
        public void Throw(Collider throwerCollider, Vector3 velocity, Vector3 angularVelocityRad)
        {
            _body.linearVelocity = velocity;
            _body.angularVelocity = angularVelocityRad;
            if (throwerCollider != null)
            {
                foreach (Collider c in GetComponentsInChildren<Collider>()) Physics.IgnoreCollision(c, throwerCollider, true);
                _ignoredThrower = throwerCollider;
                _ignoreUntil = Time.time + 0.3f;
            }
        }

        private void Update()
        {
            // Lost in the void: gone for good (keeps the physics budget and float precision).
            if (transform.position.y < _deathHeightY)
            {
                Destroy(gameObject);
                return;
            }
            if (_ignoredThrower != null && Time.time >= _ignoreUntil)
            {
                foreach (Collider c in GetComponentsInChildren<Collider>()) Physics.IgnoreCollision(c, _ignoredThrower, false);
                _ignoredThrower = null;
            }
            if (throwTrail != null) throwTrail.emitting = !_body.IsSleeping() && _body.linearVelocity.sqrMagnitude > trailMinSpeed * trailMinSpeed;
        }

        private void OnCollisionEnter(Collision collision)
        {
            float speed = collision.relativeVelocity.magnitude;
            if (speed < ImpactSoundMinSpeed) return;
            if (Time.time - _lastImpactTime < ImpactSoundCooldownSec) return;
            _lastImpactTime = Time.time;

            Vector3 point = collision.GetContact(0).point;
            float volume = Mathf.InverseLerp(ImpactSoundMinSpeed, 15f, speed);
            SfxPlayer.PlayAt(itemId == ItemIds.Brick ? Sfx.KnockStone : Sfx.KnockWood, point, 0.3f + 0.7f * volume);
            if (speed > 6f)
            {
                ImpactFx.Emit(Fx.Chips, point, Mathf.RoundToInt(4 + 8 * volume), ChipColor);
                ImpactFx.Emit(Fx.Dust, point, 3, new Color(0.85f, 0.82f, 0.75f, 0.6f));
            }
        }

        private Color ChipColor => itemId == ItemIds.Brick ? new Color(0.72f, 0.35f, 0.25f) : new Color(0.7f, 0.5f, 0.3f);

        public static float MassOf(ItemsConfig items, string id)
        {
            switch (id)
            {
                case ItemIds.Plank: return items.plankMassKg;
                case ItemIds.Brick: return items.brickMassKg;
                default: return items.crateMassKg;
            }
        }
    }
}
