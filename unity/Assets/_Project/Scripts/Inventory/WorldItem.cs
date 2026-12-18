using System.Collections.Generic;
using BustWars.Core.Config;
using BustWars.Core.Inventory;
using BustWars.Game.Audio;
using BustWars.Game.Combat;
using BustWars.Game.Config;
using BustWars.Game.Feel;
using BustWars.Game.Network;
using BustWars.Game.Player;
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
        private Collider _ignoredVictim;  // a player just hit: the object must not block their knockback
        private float _victimIgnoreUntil;
        private PlayerVitals _thrower;  // who threw it: never hurts its own thrower
        private bool _armed;            // a thrown object hurts the first player it hits hard enough
        private BalanceConfig _balance;

        /// <summary>Every item currently in the world (debug overlay, perf checks).</summary>
        public static IReadOnlyList<WorldItem> Active => ActiveItems;

        public string ItemId => itemId;
        public Rigidbody Body => _body;

        /// <summary>How many this object holds: 1, or a whole stack dropped by a dead player (host only).</summary>
        public int Count { get; set; } = 1;

        /// <summary>Who threw or dropped it last (rules side), null on the ground.</summary>
        public PlayerVitals Thrower => _thrower;
        /// <summary>A lit bomb or a flying swap ball: nobody can pick it up.</summary>
        public bool Locked { get; set; }
        /// <summary>Rules side: the item just left a hand (throw or drop). Rare items start their effect here.</summary>
        public event System.Action Thrown;

        private float _deathHeightY = float.NegativeInfinity;
        private Vector3 _lastPosition;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => ActiveItems.Clear();

        private void Awake()
        {
            _body = GetComponent<Rigidbody>();
            _body.interpolation = RigidbodyInterpolation.Interpolate;
            _body.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;
            BalanceConfig balance = BalanceLoader.Current;
            _balance = balance;
            if (PhysicsLayers.IsLoose(itemId))
                foreach (Collider c in GetComponentsInChildren<Collider>(true)) c.gameObject.layer = PhysicsLayers.LooseItem;
            if (balance != null)
            {
                _body.mass = MassOf(balance.items, itemId);
                _deathHeightY = balance.arena.deathHeightY;
            }
            if (throwTrail != null) throwTrail.emitting = false;
        }

        private void OnEnable()
        {
            ActiveItems.Add(this);
            _armed = false; // pooled objects come back harmless
            _thrower = null;
            _ignoredVictim = null;
            Locked = false;
        }
        private void OnDisable() => ActiveItems.Remove(this);

        /// <summary>Launch from a hand: velocity and spin, ignoring the thrower's body for a moment.</summary>
        /// <param name="lagSec">Thrown from another machine: how late that player saw the others (SeenFlight), checked from the eyes.</param>
        public void Throw(Collider throwerCollider, Vector3 velocity, Vector3 angularVelocityRad, Vector3 eye = default, float lagSec = 0f)
        {
            _body.linearVelocity = velocity;
            _body.angularVelocity = angularVelocityRad;
            _thrower = throwerCollider != null ? throwerCollider.GetComponentInParent<PlayerVitals>() : null;
            _armed = true;
            if (throwerCollider != null)
            {
                foreach (Collider c in GetComponentsInChildren<Collider>()) Physics.IgnoreCollision(c, throwerCollider, true);
                _ignoredThrower = throwerCollider;
                _ignoreUntil = Time.time + 0.3f;
            }
            Thrown?.Invoke();
            if (HitsPlayers) SeenFlight.Begin(gameObject, _thrower, eye, lagSec, OnSeenHit);
        }

        private bool IsMissile => itemId == ItemIds.Brick || itemId == ItemIds.Crate;
        private bool HitsPlayers => IsMissile || itemId == ItemIds.SwapBall;

        // Rules, for a thrower on another machine: it met that player where the thrower saw them.
        private void OnSeenHit(PlayerVitals target, Vector3 point, Vector3 dir)
        {
            if (TryGetComponent(out SwapBall swap)) swap.Meet(target);
            else if (_armed && IsMissile && _body.linearVelocity.magnitude >= _balance.combat.itemHitMinSpeed)
                HurtPlayer(target, target.GetComponent<CharacterController>(), point, dir);
        }

        private void Update()
        {
            // Lost in the void: gone for good (keeps the physics budget and float precision). Host decides.
            if (transform.position.y < _deathHeightY && Net.HasAuthority)
            {
                Net.Despawn(gameObject);
                return;
            }
            if (_ignoredThrower != null && Time.time >= _ignoreUntil)
            {
                foreach (Collider c in GetComponentsInChildren<Collider>()) Physics.IgnoreCollision(c, _ignoredThrower, false);
                _ignoredThrower = null;
            }
            if (_ignoredVictim != null && Time.time >= _victimIgnoreUntil)
            {
                foreach (Collider c in GetComponentsInChildren<Collider>()) Physics.IgnoreCollision(c, _ignoredVictim, false);
                _ignoredVictim = null;
            }
            if (throwTrail != null)
            {
                // Measured from the movement, so it also works on clients where the body only follows.
                float dt = Time.deltaTime;
                float speedSqr = dt > 0f ? (transform.position - _lastPosition).sqrMagnitude / (dt * dt) : 0f;
                throwTrail.emitting = speedSqr > trailMinSpeed * trailMinSpeed;
            }
            _lastPosition = transform.position;
        }

        private void OnCollisionEnter(Collision collision)
        {
            float speed = collision.relativeVelocity.magnitude;
            if (_armed && Net.HasAuthority) TryHurtPlayer(collision, speed);
            if (speed < ImpactSoundMinSpeed) return;
            if (Time.time - _lastImpactTime < ImpactSoundCooldownSec) return;
            _lastImpactTime = Time.time;

            Vector3 point = collision.GetContact(0).point;
            // Online, only the host simulates: it tells every machine to play the impact.
            if (Net.IsOnline && TryGetComponent(out NetworkItem net) && net.IsSpawned) net.AnnounceImpact(point, speed);
            else PlayImpact(point, speed);
        }

        // Rules (offline or host): a thrown crate or brick hurts and pushes the first player it hits fast enough.
        private void TryHurtPlayer(Collision collision, float speed)
        {
            var target = collision.collider.GetComponentInParent<PlayerVitals>();
            if (target == null)
            {
                // A crate or brick thrown hard into a piece damages it (GDD section 9), then it is just an object.
                if (_balance != null && speed >= _balance.combat.itemHitMinSpeed
                    && Core.Building.StructureRules.ThrownSource(itemId, out Core.Building.DamageSource source))
                    Building.Structure.TryHit(collision.collider, source, collision.GetContact(0).point, _thrower);
                if (collision.collider.attachedRigidbody == null) // hit the world: just an object now
                {
                    _armed = false;
                    SeenFlight.End(gameObject);
                }
                return;
            }
            if (target == _thrower || _balance == null || speed < _balance.combat.itemHitMinSpeed) return;
            if (!IsMissile) return; // rare items have their own effect
            HurtPlayer(target, collision.collider, collision.GetContact(0).point, target.transform.position - collision.GetContact(0).point);
        }

        private void HurtPlayer(PlayerVitals target, Collider body, Vector3 point, Vector3 push)
        {
            _armed = false;
            SeenFlight.End(gameObject);
            float damage = itemId == ItemIds.Brick ? _balance.weapons.brick.damage : _balance.weapons.crate.damage;
            push.y = 0f;
            if (push.sqrMagnitude < 1e-4f) push = _body.linearVelocity;
            target.AuthorityHit(damage, push.normalized, _balance.combat.itemKnockbackM, _thrower, point);

            // Bounce back off the body and let it fly free: an object stuck against the victim would stop the knockback.
            _body.linearVelocity = -push.normalized * 2f + Vector3.up * 2f;
            if (_ignoredVictim != null)
                foreach (Collider c in GetComponentsInChildren<Collider>()) Physics.IgnoreCollision(c, _ignoredVictim, false);
            _ignoredVictim = body;
            _victimIgnoreUntil = Time.time + 0.5f;
            foreach (Collider c in GetComponentsInChildren<Collider>()) Physics.IgnoreCollision(c, _ignoredVictim, true);
        }

        /// <summary>Knock sound, and chips and dust on hard impacts.</summary>
        public void PlayImpact(Vector3 point, float speed)
        {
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
                case ItemIds.Gold: return items.coinMassKg;
                default: return items.crateMassKg;
            }
        }
    }
}
