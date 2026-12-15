using BustWars.Core.Combat;
using BustWars.Core.Config;
using BustWars.Game.Audio;
using BustWars.Game.Config;
using BustWars.Game.Feel;
using BustWars.Game.Inventory;
using BustWars.Game.Network;
using BustWars.Game.Player;
using UnityEngine;

namespace BustWars.Game.Combat
{
    /// <summary>
    /// M1 step 7: left click with an empty or non-throwable slot punches. Knockback comes from
    /// Core.Combat.HitResolver (hand: 2 m, more with momentum). Pushes training dummies and loose objects.
    /// </summary>
    public sealed class HandAttack : MonoBehaviour
    {
        [SerializeField] private PlayerInputReader input;
        [SerializeField] private PlayerMotor motor;
        [SerializeField] private ItemThrower thrower;
        [SerializeField] private Transform view;

        private readonly RaycastHit[] _hits = new RaycastHit[8];
        private BalanceConfig _balance;
        private CharacterController _body;
        private float _readyAt;
        private PlayerActions _actions; // online only: the requests sent to the host
        private PlayerVitals _vitals;

        private void Awake()
        {
            _balance = BalanceLoader.Current;
            if (_balance == null) { enabled = false; return; }
            _body = GetComponent<CharacterController>();
            _actions = GetComponent<PlayerActions>();
            _vitals = GetComponent<PlayerVitals>();
        }

        private void Update()
        {
            // One click, one action: a click that just threw the last object never punches too.
            if (!input.AttackPressed || thrower.HasThrowableSelected || thrower.ThrewFrame == Time.frameCount
                || motor.Model.Launched || (_vitals != null && _vitals.IsDead)) return;
            if (Time.time < _readyAt) return;
            _readyAt = Time.time + _balance.weapons.hand.cooldownSec;
            // Offline the hit is resolved here; online the host resolves it and every machine shows it.
            if (Net.IsOnline) _actions.RequestPunch(view.position, view.forward, motor.Velocity);
            else
            {
                bool hit = AuthorityPunch(view.position, view.forward, motor.Velocity, out Vector3 point);
                PlayFeedback(hit, point, true);
            }
        }

        /// <summary>
        /// Rules of a punch (offline or on the host): the closest thing in reach is pushed by the hand's
        /// knockback (HitResolver, with momentum). Returns whether something was hit, and where.
        /// </summary>
        public bool AuthorityPunch(Vector3 eye, Vector3 dir, Vector3 attackerVelocity, out Vector3 point)
        {
            point = eye + dir * _balance.combat.handRangeM;
            if (_vitals != null)
            {
                if (_vitals.IsDead) return false;
                _vitals.AuthorityNotifyAction(); // hitting ends the spawn invulnerability
            }
            dir = dir.normalized;
            int n = Physics.SphereCastNonAlloc(eye, _balance.combat.handRadiusM, dir, _hits, _balance.combat.handRangeM, ~0, QueryTriggerInteraction.Ignore);
            int best = -1;
            for (int i = 0; i < n; i++)
            {
                if (_hits[i].collider == _body || _hits[i].distance <= 0f) continue;
                if (best < 0 || _hits[i].distance < _hits[best].distance) best = i;
            }
            if (best < 0) return false;

            RaycastHit hit = _hits[best];
            point = hit.point;
            Vector3 v = attackerVelocity;
            var target = hit.collider.GetComponentInParent<PlayerVitals>();
            HitZone zone = target != null ? ZoneOf(target, hit.point) : HitZone.Body;
            HitOutcome outcome = HitResolver.Melee(_balance, _balance.weapons.hand, zone,
                new Vector2(v.x, v.z).magnitude, v.y);
            Vector3 push = Vector3.ProjectOnPlane(dir, Vector3.up).normalized;

            if (target != null)
                target.AuthorityHit(outcome.Damage, push, outcome.KnockbackM, _vitals, hit.point);
            else if (hit.collider.GetComponentInParent<TrainingDummy>() is TrainingDummy dummy)
                dummy.Push(push, outcome.KnockbackM);
            else if (hit.rigidbody != null && !hit.rigidbody.isKinematic)
                hit.rigidbody.AddForce((push + Vector3.up * 0.3f) * (outcome.KnockbackM * _balance.combat.handObjectSpeedPerM),
                    ForceMode.VelocityChange);
            return true;
        }

        // Head: the top of the body (GDD: a sphere glued to the silhouette), lower when crouched.
        private HitZone ZoneOf(PlayerVitals target, Vector3 point)
        {
            var cc = target.GetComponent<CharacterController>();
            float top = target.transform.position.y + (cc != null ? cc.height : 1.8f);
            return point.y >= top - _balance.combat.headHeightM ? HitZone.Head : HitZone.Body;
        }

        /// <summary>Punch feedback: "paf" and a flash on a hit, a swing otherwise; the shake is for the puncher only.</summary>
        public void PlayFeedback(bool hit, Vector3 point, bool isPuncher)
        {
            if (!hit)
            {
                if (isPuncher) SfxPlayer.Play2D(Sfx.Swing, 0.5f);
                return;
            }
            SfxPlayer.PlayAt(Sfx.Paf, point);
            ImpactFx.Emit(Fx.Flash, point, 1, new Color(1f, 0.95f, 0.7f, 0.9f));
            if (isPuncher) GameFeel.Light();
        }
    }
}
