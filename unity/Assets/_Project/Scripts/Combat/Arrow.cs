using BustWars.Core.Combat;
using BustWars.Core.Config;
using BustWars.Game.Audio;
using BustWars.Game.Config;
using BustWars.Game.Feel;
using BustWars.Game.Network;
using UnityEngine;

namespace BustWars.Game.Combat
{
    /// <summary>
    /// M3 step 2: a flying arrow. Physics only runs where the rules run (offline or on the host): it points
    /// along its flight, hurts the first player it hits (HitResolver.Arrow: damage by charge, head x1.5,
    /// 2 m knockback; teammates are only pushed), then sticks where it landed and disappears after
    /// weapons.bow.arrowLifeSec. It never hits its own shooter.
    /// </summary>
    [RequireComponent(typeof(Rigidbody))]
    public sealed class Arrow : MonoBehaviour
    {
        private BalanceConfig _balance;
        private Rigidbody _body;
        private Collider[] _colliders;
        private PlayerVitals _shooter;
        private Collider _shooterCollider;
        private float _charge;
        private bool _flying;
        private float _despawnAt;

        private void Awake()
        {
            _balance = BalanceLoader.Current;
            _body = GetComponent<Rigidbody>();
            _body.interpolation = RigidbodyInterpolation.Interpolate;
            _body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            _colliders = GetComponentsInChildren<Collider>();
        }

        private void OnEnable()
        {
            _flying = false;
            _despawnAt = float.MaxValue;
            SetSolid(true); // pooled
        }

        /// <summary>Rules side: sends the arrow off. The shooter's body is ignored for the whole flight.</summary>
        /// <param name="lagSec">Shot from another machine: how late that player saw the others (SeenFlight).</param>
        public void Launch(Collider shooterCollider, PlayerVitals shooter, Vector3 velocity, float charge, Vector3 eye, float lagSec)
        {
            _shooter = shooter;
            _charge = charge;
            _flying = true;
            _body.isKinematic = false;
            _body.linearVelocity = velocity;
            _despawnAt = Time.time + (_balance != null ? _balance.weapons.bow.arrowLifeSec : 6f);
            if (_shooterCollider != null) SetIgnored(_shooterCollider, false);
            _shooterCollider = shooterCollider;
            if (_shooterCollider != null) SetIgnored(_shooterCollider, true);
            SeenFlight.Begin(gameObject, shooter, eye, lagSec, (target, point, dir) => Land(target, null, point, dir));
        }

        private void SetSolid(bool solid)
        {
            foreach (Collider c in _colliders) c.enabled = solid;
        }

        private void SetIgnored(Collider other, bool ignore)
        {
            foreach (Collider c in _colliders) Physics.IgnoreCollision(c, other, ignore);
        }

        private void FixedUpdate()
        {
            if (!_flying) return;
            Vector3 v = _body.linearVelocity;
            if (v.sqrMagnitude > 0.5f) _body.MoveRotation(Quaternion.LookRotation(v));
        }

        private void Update()
        {
            if (Net.HasAuthority && Time.time >= _despawnAt) Net.Despawn(gameObject);
        }

        private void OnCollisionEnter(Collision collision)
        {
            if (!_flying || !Net.HasAuthority) return;
            Vector3 point = collision.GetContact(0).point;
            Vector3 dir = _body.linearVelocity.sqrMagnitude > 0.01f ? _body.linearVelocity.normalized : transform.forward;

            Land(collision.collider.GetComponentInParent<PlayerVitals>(), collision.collider, point, dir);
        }

        // The end of the flight: in a player, in a piece, or in the scenery.
        private void Land(PlayerVitals target, Collider struck, Vector3 point, Vector3 dir)
        {
            if (!_flying) return;
            _flying = false;
            SeenFlight.End(gameObject);
            if (target != null && target != _shooter && _balance != null)
            {
                var cc = target.GetComponent<CharacterController>();
                float top = target.transform.position.y + (cc != null ? cc.height : 1.8f);
                HitZone zone = point.y >= top - _balance.combat.headHeightM ? HitZone.Head : HitZone.Body;
                HitOutcome hit = HitResolver.Arrow(_balance, _charge, zone);
                Vector3 push = Vector3.ProjectOnPlane(dir, Vector3.up).normalized;
                target.AuthorityHit(hit.Damage, push, hit.KnockbackM, _shooter, point);
                _despawnAt = Time.time + 0.05f; // never left stuck in a moving body
                SetSolid(false);                // nor in the way of the knockback
            }
            else if (target == null && Building.Structure.TryHit(struck, Core.Building.DamageSource.Arrow, point, _shooter))
                _despawnAt = Mathf.Min(_despawnAt, Time.time + 3f); // the piece may break: do not float for long
            // Stick where it landed.
            _body.isKinematic = true;
            transform.position = point - dir * 0.25f;
            transform.rotation = Quaternion.LookRotation(dir);
            if (TryGetComponent(out NetworkArrow net) && net.IsSpawned) net.AnnounceImpact(point, target != null);
            else PlayImpact(point, target != null);
        }

        /// <summary>The thunk of a landing arrow (a player hit already has its own hurt feedback).</summary>
        public void PlayImpact(Vector3 point, bool hitPlayer)
        {
            if (hitPlayer) return;
            SfxPlayer.PlayAt(Sfx.ArrowThunk, point, 0.8f);
            ImpactFx.Emit(Fx.Dust, point, 3, new Color(0.85f, 0.82f, 0.75f, 0.6f));
        }
    }
}
