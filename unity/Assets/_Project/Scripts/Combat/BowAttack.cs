using BustWars.Core.Combat;
using BustWars.Core.Config;
using BustWars.Core.Inventory;
using BustWars.Game.Audio;
using BustWars.Game.Config;
using BustWars.Game.Inventory;
using BustWars.Game.Network;
using BustWars.Game.Player;
using UnityEngine;

namespace BustWars.Game.Combat
{
    /// <summary>
    /// M3 step 2: the bow (GDD section 6). Right click held draws it (full in weapons.bow.chargeSec, the same
    /// on the ground and in the air), releasing shoots; a left click shoots at once (weakest). Each shot takes
    /// one arrow from the arrow stack: no arrows, no shot. Arrows fly on a curve (gravity), no aim help.
    /// </summary>
    public sealed class BowAttack : MonoBehaviour
    {
        [SerializeField] private PlayerInputReader input;
        [SerializeField] private PlayerMotor motor;
        [SerializeField] private PlayerInventoryHolder holder;
        [SerializeField] private HeldItemView held;
        [SerializeField] private Transform view;
        [SerializeField] private Arrow arrowPrefab;
        [SerializeField] private float spawnDistanceM = 0.6f;

        private BalanceConfig _balance;
        private CharacterController _body;
        private PlayerActions _actions;
        private PlayerVitals _vitals;
        private bool _drawing;
        private float _heldSec;
        private float _readyAt;

        public bool HasBowSelected => holder.Inventory != null && holder.Inventory.Selected.ItemId == ItemIds.Bow;
        /// <summary>Draw of the bow in hand, 0..1 (first-person view, crosshair).</summary>
        public float Draw => _drawing ? WeaponRules.BowCharge(_balance, _heldSec) : 0f;

        private void Awake()
        {
            _balance = BalanceLoader.Current;
            if (_balance == null || arrowPrefab == null) { enabled = false; return; }
            _body = GetComponent<CharacterController>();
            _actions = GetComponent<PlayerActions>();
            _vitals = GetComponent<PlayerVitals>();
        }

        private void OnDisable() => _drawing = false;

        private void Update()
        {
            bool canShoot = HasBowSelected && !motor.Model.Helpless && (_vitals == null || !_vitals.IsDead);
            if (!canShoot)
            {
                if (_drawing) StopDraw();
                return;
            }
            if (_drawing)
            {
                _heldSec += Time.deltaTime;
                if (held != null) held.SetDraw(Draw);
                if (input.ChargeReleased || !input.ChargeHeld) Release(Draw);
            }
            else if (input.ChargeHeld && Time.time >= _readyAt)
            {
                if (!HasArrows()) return;
                _drawing = true;
                _heldSec = 0f;
                SfxPlayer.Play2D(Sfx.BowDraw, 0.5f);
            }
            else if (input.AttackPressed && Time.time >= _readyAt)
            {
                if (HasArrows()) Shoot(0f);
            }
        }

        private bool HasArrows()
        {
            if (holder.Inventory.CountOf(ItemIds.Arrow) > 0) return true;
            holder.OnRefused("bow.noArrows");
            return false;
        }

        private void Release(float charge)
        {
            StopDraw();
            Shoot(charge);
        }

        private void StopDraw()
        {
            _drawing = false;
            _heldSec = 0f;
            if (held != null) held.SetDraw(0f);
        }

        // Local player's shot: instant sound and arrow count, the host makes the real arrow online.
        private void Shoot(float charge)
        {
            _readyAt = Time.time + _balance.weapons.bow.cooldownSec;
            int slot = holder.Inventory.SelectedIndex;
            if (Net.HasAuthority) AuthorityShoot(slot, view.position, view.forward, charge);
            else
            {
                holder.Inventory.TryRemove(ItemIds.Arrow, 1); // the host's snapshot corrects it if refused
                holder.OnContentsChanged(-1);
                float lag = GetComponent<PredictedMotor>().ViewLagSec;
                Vector3 eye = view.position, dir = view.forward, at = eye + dir * spawnDistanceM;
                float damage = HitResolver.Arrow(_balance, charge, HitZone.Body).Damage;
                _actions.RequestShoot(slot, eye, dir, charge, lag, FlightGhost.Launch(arrowPrefab.gameObject, gameObject, eye, at,
                    dir * WeaponRules.ArrowSpeed(_balance, charge), lag, true, Vector3.zero, damage));
            }
            PlayShotFeedback(charge, true);
        }

        /// <summary>
        /// Rules of a shot (offline or on the host): the bow must be in that slot and an arrow in the
        /// inventory; the arrow leaves from the eyes along dir at a speed set by the charge.
        /// </summary>
        /// <returns>The arrow, or null when refused.</returns>
        public Arrow AuthorityShoot(int slot, Vector3 eye, Vector3 dir, float charge, float lagSec = 0f)
        {
            var inv = holder.Inventory;
            if (slot < 0 || slot >= inv.SlotCount || inv[slot].ItemId != ItemIds.Bow) return null;
            if (_vitals != null && _vitals.IsDead) return null;
            dir = dir.normalized;
            if (dir.sqrMagnitude < 0.5f || !inv.TryRemove(ItemIds.Arrow, 1)) return null;
            if (_vitals != null) _vitals.AuthorityNotifyAction(); // shooting ends the spawn invulnerability

            charge = Mathf.Clamp01(charge);
            Arrow arrow = Net.Spawn(arrowPrefab, eye + dir * spawnDistanceM, Quaternion.LookRotation(dir));
            if (arrow != null) arrow.Launch(_body, _vitals, dir * WeaponRules.ArrowSpeed(_balance, charge), charge, eye, lagSec);
            holder.OnContentsChanged(-1);
            return arrow;
        }

        /// <summary>The twang: louder with a full draw. The shooter hears it in 2D.</summary>
        public void PlayShotFeedback(float charge, bool isShooter)
        {
            float volume = 0.5f + 0.5f * Mathf.Clamp01(charge);
            if (isShooter) SfxPlayer.Play2D(Sfx.BowShot, volume);
            else SfxPlayer.PlayAt(Sfx.BowShot, transform.position + Vector3.up * 1.5f, volume);
            if (held != null) held.PlaySwing();
        }
    }
}
