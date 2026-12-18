using BustWars.Core.Bust;
using BustWars.Core.Combat;
using BustWars.Core.Config;
using BustWars.Core.Inventory;
using BustWars.Game.Audio;
using BustWars.Game.Bust;
using BustWars.Game.Config;
using BustWars.Game.Feel;
using BustWars.Game.Inventory;
using BustWars.Game.Network;
using BustWars.Game.Player;
using UnityEngine;

namespace BustWars.Game.Combat
{
    /// <summary>
    /// M3 step 2: left click hits with what is in hand: bare hand, pickaxe, bat or mallet (GDD section 6).
    /// Each weapon has a short visible preparation (windupSec, seen by everyone) before the hit lands, then
    /// its cooldown. The hit itself is resolved where the rules run (offline or on the host): players,
    /// training dummies, busts (only heavy hits really move them) and loose objects.
    /// Thrown objects and the bow have their own scripts.
    /// </summary>
    public sealed class MeleeAttack : MonoBehaviour
    {
        [SerializeField] private PlayerInputReader input;
        [SerializeField] private PlayerMotor motor;
        [SerializeField] private ItemThrower thrower;
        [SerializeField] private PlayerInventoryHolder holder;
        [SerializeField] private HeldItemView held;
        [SerializeField] private Transform view;

        private readonly RaycastHit[] _hits = new RaycastHit[8];
        private BalanceConfig _balance;
        private CharacterController _body;
        private PlayerActions _actions; // online only: the requests sent to the host
        private PlayerVitals _vitals;
        private float _readyAt;
        private float _clickUntil = -1f; // a click a little too early is kept until then
        private float _windupLeft = -1f; // >= 0 while the weapon is raised
        private int _windupSlot;

        private void Awake()
        {
            _balance = BalanceLoader.Current;
            if (_balance == null) { enabled = false; return; }
            _body = GetComponent<CharacterController>();
            _actions = GetComponent<PlayerActions>();
            _vitals = GetComponent<PlayerVitals>();
        }

        private void OnDisable() => _windupLeft = _clickUntil = -1f;

        private bool Dead => _vitals != null && _vitals.IsDead;

        private void Update()
        {
            if (_windupLeft >= 0f)
            {
                _windupLeft -= Time.deltaTime;
                if (Dead) _windupLeft = -1f;
                else if (_windupLeft < 0f) Strike();
                return;
            }

            // One click, one action: a click that just threw the last object never hits too.
            string item = holder.Inventory.Selected.ItemId;
            if (thrower.HasThrowableSelected || item == ItemIds.Bow || ItemIds.IsUsedOnClick(item)
                || ItemIds.IsPlaceable(item) // a piece in hand is placed (PlayerBuilder), never a punch
                || thrower.ThrewFrame == Time.frameCount || motor.Model.Helpless || Dead)
            {
                _clickUntil = -1f;
                return;
            }
            if (input.AttackPressed) _clickUntil = Time.time + _balance.combat.attackBufferSec;
            if (Time.time < _readyAt || Time.time > _clickUntil) return;
            _clickUntil = -1f;

            MeleeWeaponConfig weapon = WeaponRules.Melee(_balance, item);
            _readyAt = Time.time + weapon.cooldownSec;
            _windupSlot = holder.Inventory.SelectedIndex;
            if (weapon.windupSec <= 0f)
            {
                Strike();
                return;
            }
            _windupLeft = weapon.windupSec;
            if (held != null) held.PlayWindup(weapon.windupSec);
            if (Net.IsOnline) _actions.RequestWindup(weapon.windupSec); // the others see the weapon go up
        }

        // The preparation is over: the hit lands where the player looks now (aiming during the windup counts).
        private void Strike()
        {
            _windupLeft = -1f;
            if (held != null) held.PlaySwing();
            if (!Net.HasAuthority)
            {
                StrikeFromAfar();
                return;
            }
            if (Net.IsOnline)
            {
                _actions.RequestMelee(_windupSlot, view.position, view.forward, motor.Velocity);
                return;
            }
            bool hit = AuthorityMelee(_windupSlot, view.position, view.forward, motor.Velocity, out Vector3 point, out string itemId);
            PlayFeedback(itemId, hit, point, true);
        }

        // Not the host: what this player sees is what counts. The hit is shown at once, and the host only checks that
        // the body was there a moment ago.
        private void StrikeFromAfar()
        {
            string item = WeaponIn(_windupSlot);
            MeleeWeaponConfig weapon = WeaponRules.Melee(_balance, item);
            Vector3 eye = view.position, dir = view.forward;
            bool hit = Nearest(eye, dir, weapon.rangeM, out RaycastHit world);
            Vector3 point = hit ? world.point : eye + dir * weapon.rangeM;
            PlayerVitals target = NearestBody(eye, dir, weapon.rangeM, hit ? world.distance : float.MaxValue, true, out float at, out float height);
            if (target != null) point = eye + dir * at;
            _actions.RequestMelee(_windupSlot, eye, dir, motor.Velocity, target, height);
            PlayFeedback(item, hit || target != null, point, true);
            if (target != null && target.Team != _vitals.Team && !target.IsInvulnerable) target.PlayHurtAhead(weapon.damage, point);
        }

        private string WeaponIn(int slot)
        {
            var inv = holder.Inventory;
            string id = slot >= 0 && slot < inv.SlotCount ? inv[slot].ItemId : null;
            return WeaponRules.IsMelee(id) ? id : null; // anything else in hand punches
        }

        // The closest player a swing meets before that distance, where they are drawn on this machine or where they really are.
        // Players can stand inside each other, so this is geometry and not a physics cast (a cast misses what it starts in).
        private PlayerVitals NearestBody(Vector3 eye, Vector3 dir, float rangeM, float before, bool asDrawn, out float at, out float height)
        {
            PlayerVitals target = null;
            at = before;
            height = 0f;
            foreach (PlayerMotor other in PlayerMotor.All)
            {
                if (other == motor || !other.TryGetComponent(out PlayerVitals vitals) || vitals.IsDead) continue;
                Vector3 feet = asDrawn && other.TryGetComponent(out PlayerLook look) ? look.Drawn.position : other.transform.position;
                if (!BodySweep.Touches(eye, dir, rangeM, _balance.combat.handRadiusM, feet, other.Controller.height, other.Controller.radius,
                        out float a, out float h) || a >= at) continue;
                at = a;
                height = h;
                target = vitals;
            }
            return target;
        }

        // The closest thing a swing meets, players aside.
        private bool Nearest(Vector3 eye, Vector3 dir, float rangeM, out RaycastHit hit)
        {
            hit = default;
            int n = Physics.SphereCastNonAlloc(eye, _balance.combat.handRadiusM, dir, _hits, rangeM, ~0, QueryTriggerInteraction.Ignore);
            int best = -1;
            for (int i = 0; i < n; i++)
            {
                if (_hits[i].collider == _body || _hits[i].distance <= 0f || _hits[i].collider is CharacterController) continue;
                if (best < 0 || _hits[i].distance < _hits[best].distance) best = i;
            }
            if (best >= 0) hit = _hits[best];
            return best >= 0;
        }

        /// <summary>
        /// Host, for a player on another machine: the hit it saw on that target, if the body really was within the
        /// swing a moment ago; with no target (or a refused one), only the scenery can be hit.
        /// </summary>
        public bool AuthorityMeleeSeen(int slot, Vector3 eye, Vector3 dir, Vector3 attackerVelocity, PlayerVitals target, float heightOnBody,
            out Vector3 point, out string itemId)
        {
            NetworkConfig net = _balance.network;
            MeleeWeaponConfig weapon = WeaponRules.Melee(_balance, WeaponIn(slot));
            bool seen = target != null && target != _vitals && !Dead && target.TryGetComponent(out PredictedMotor past)
                && past.WasTouchedBy(eye, dir.normalized, weapon.rangeM, _balance.combat.handRadiusM + net.rewindToleranceM, net.rewindSec);
            if (!seen) return AuthorityMelee(slot, eye, dir, attackerVelocity, out point, out itemId, false);

            itemId = WeaponIn(slot);
            _vitals.AuthorityNotifyAction();
            float height = target.GetComponent<CharacterController>().height;
            point = target.transform.position + Vector3.up * Mathf.Clamp(heightOnBody, 0f, height);
            HitPlayer(target, weapon, point, dir.normalized, attackerVelocity);
            return true;
        }

        private void HitPlayer(PlayerVitals target, MeleeWeaponConfig weapon, Vector3 point, Vector3 dir, Vector3 v)
        {
            HitOutcome outcome = HitResolver.Melee(_balance, weapon, ZoneOf(target, point), new Vector2(v.x, v.z).magnitude, v.y);
            target.AuthorityHit(outcome.Damage, Vector3.ProjectOnPlane(dir, Vector3.up).normalized, outcome.KnockbackM, _vitals, point);
        }

        /// <summary>
        /// Rules of a melee hit (offline or on the host), with the weapon in the given slot: the closest thing
        /// in reach takes the weapon's damage and knockback (HitResolver: head zone, momentum).
        /// Returns whether something was hit, where, and with what.
        /// </summary>
        public bool AuthorityMelee(int slot, Vector3 eye, Vector3 dir, Vector3 attackerVelocity, out Vector3 point, out string itemId,
            bool players = true)
        {
            itemId = WeaponIn(slot);
            MeleeWeaponConfig weapon = WeaponRules.Melee(_balance, itemId);
            point = eye + dir * weapon.rangeM;
            if (Dead) return false;
            if (_vitals != null) _vitals.AuthorityNotifyAction(); // hitting ends the spawn invulnerability

            dir = dir.normalized;
            bool scenery = Nearest(eye, dir, weapon.rangeM, out RaycastHit hit);
            Vector3 v = attackerVelocity;
            float at = scenery ? hit.distance : float.MaxValue;
            PlayerVitals target = players ? NearestBody(eye, dir, weapon.rangeM, at, false, out at, out _) : null;
            if (target != null)
            {
                point = eye + dir * at;
                HitPlayer(target, weapon, point, dir, v);
                return true;
            }
            if (!scenery) return false;

            point = hit.point;
            HitOutcome outcome = HitResolver.Melee(_balance, weapon, HitZone.Body, new Vector2(v.x, v.z).magnitude, v.y);
            Vector3 push = Vector3.ProjectOnPlane(dir, Vector3.up).normalized;

            if (hit.collider.GetComponentInParent<TrainingDummy>() is TrainingDummy dummy)
                dummy.Push(push, outcome.KnockbackM);
            else if (hit.collider.GetComponentInParent<BustController>() is BustController bust)
            {
                Bounds b = hit.collider.bounds;
                if (WeaponRules.BustHit(itemId, hit.point.y >= b.center.y, out BustHitKind kind))
                    bust.ApplyHit(kind, push, hit.point, _vitals);
            }
            else if (Building.Structure.TryHit(hit.collider, Core.Building.StructureRules.MeleeSource(itemId), hit.point, _vitals)) { }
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

        /// <summary>
        /// Hit feedback on every machine: each weapon has its own impact sound and flash, a swing otherwise;
        /// the attacker feels heavy hits more.
        /// </summary>
        public void PlayFeedback(string itemId, bool hit, Vector3 point, bool isAttacker)
        {
            if (!hit)
            {
                if (isAttacker) SfxPlayer.Play2D(Sfx.Swing, itemId == ItemIds.Mallet ? 0.8f : 0.5f);
                return;
            }
            if (held != null) held.PlayHit(itemId == ItemIds.Mallet);
            switch (itemId)
            {
                case ItemIds.Mallet:
                    SfxPlayer.PlayAt(Sfx.MalletHit, point);
                    ImpactFx.Emit(Fx.Dust, point, 10, new Color(0.9f, 0.88f, 0.8f, 0.8f));
                    ImpactFx.Emit(Fx.Ring, point, 1, new Color(1f, 0.97f, 0.88f), 1.7f);
                    ImpactFx.Blow(point, new Color(1f, 0.78f, 0.25f), 2f);
                    if (isAttacker) GameFeel.Heavy();
                    break;
                case ItemIds.Bat:
                    SfxPlayer.PlayAt(Sfx.BatHit, point);
                    ImpactFx.Blow(point, new Color(1f, 0.9f, 0.45f), 1.4f);
                    if (isAttacker) GameFeel.Light();
                    break;
                case ItemIds.Pickaxe:
                    SfxPlayer.PlayAt(Sfx.PickaxeHit, point);
                    ImpactFx.Emit(Fx.Chips, point, 6, new Color(0.6f, 0.6f, 0.62f));
                    ImpactFx.Emit(Fx.Sparks, point, 9, new Color(1f, 0.75f, 0.3f));
                    if (isAttacker) GameFeel.Light();
                    break;
                default:
                    SfxPlayer.PlayAt(Sfx.Paf, point);
                    ImpactFx.Blow(point, new Color(1f, 0.95f, 0.7f), 0.8f);
                    if (isAttacker) GameFeel.Light();
                    break;
            }
        }
    }
}
