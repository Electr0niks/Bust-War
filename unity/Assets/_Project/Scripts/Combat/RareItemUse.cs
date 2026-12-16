using BustWars.Core.Config;
using BustWars.Core.Inventory;
using BustWars.Game.Config;
using BustWars.Game.Inventory;
using BustWars.Game.Network;
using BustWars.Game.Player;
using UnityEngine;

namespace BustWars.Game.Combat
{
    /// <summary>
    /// M3 step 4: left click with a rare item that is not thrown (GDD section 7): the bowling ball is rolled
    /// ahead along the ground, the magnet is switched on (single use). No sprinting while carrying the ball.
    /// The bomb and the swap ball are thrown like any object (ItemThrower).
    /// </summary>
    public sealed class RareItemUse : MonoBehaviour
    {
        [SerializeField] private PlayerInputReader input;
        [SerializeField] private PlayerMotor motor;
        [SerializeField] private PlayerInventoryHolder holder;
        [SerializeField] private Transform view;
        [SerializeField] private HeldItemView held;
        [SerializeField] private float rollSpawnDistanceM = 1.1f;

        private readonly Collider[] _overlaps = new Collider[8];
        private BalanceConfig _balance;
        private CharacterController _body;
        private PlayerActions _actions;
        private PlayerVitals _vitals;
        private PlayerMagnet _magnet;

        private void Awake()
        {
            _balance = BalanceLoader.Current;
            if (_balance == null) { enabled = false; return; }
            _body = GetComponent<CharacterController>();
            _actions = GetComponent<PlayerActions>();
            _vitals = GetComponent<PlayerVitals>();
            _magnet = GetComponent<PlayerMagnet>();
        }

        private void OnDisable()
        {
            if (motor != null) motor.SprintBlocked = false;
        }

        private void Update()
        {
            string id = holder.Inventory != null ? holder.Inventory.Selected.ItemId : null;
            motor.SprintBlocked = holder.Inventory != null && holder.Inventory.CountOf(ItemIds.BowlingBall) > 0; // heavy: no sprint while carried
            if (!input.AttackPressed || !ItemIds.IsUsedOnClick(id) || (_vitals != null && _vitals.IsDead)) return;
            int slot = holder.Inventory.SelectedIndex;
            if (Net.HasAuthority)
            {
                if (!AuthorityUse(slot, view.forward)) return;
            }
            else _actions.RequestUseRare(slot, view.forward);
            if (held != null) held.PlaySwing();
        }

        /// <summary>Rules of a click with a rare item (offline or host). Returns whether it was used.</summary>
        public bool AuthorityUse(int slot, Vector3 lookDir)
        {
            var inv = holder.Inventory;
            if (slot < 0 || slot >= inv.SlotCount || (_vitals != null && _vitals.IsDead)) return false;
            string id = inv[slot].ItemId;
            if (!ItemIds.IsUsedOnClick(id)) return false;

            if (id == ItemIds.BowlingBall && !TryRoll(lookDir)) return false;
            inv.Select(slot);
            inv.TakeOneFromSelected();
            if (id == ItemIds.Magnet)
            {
                _magnet.AuthorityActivate();
                if (Net.IsOnline) _actions.AnnounceMagnet(_balance.rareItems.magnet.durationSec);
                else _magnet.PlayActive(_balance.rareItems.magnet.durationSec);
            }
            if (_vitals != null) _vitals.AuthorityNotifyAction();
            holder.OnContentsChanged(-1);
            if (Net.IsOnline)
            {
                _actions.SendInventoryToOwner();
                _actions.AnnounceGesture();
            }
            return true;
        }

        // The ball appears on the ground in front of the feet and rolls along the flat look direction.
        private bool TryRoll(Vector3 lookDir)
        {
            Vector3 flat = Vector3.ProjectOnPlane(lookDir, Vector3.up);
            if (flat.sqrMagnitude < 0.01f) flat = transform.forward;
            flat.Normalize();
            Vector3 at = transform.position + flat * rollSpawnDistanceM + Vector3.up * 0.45f;
            if (Blocked(at))
            {
                holder.OnRefused("throw.blocked");
                return false;
            }
            WorldItem ball = holder.Spawn(ItemIds.BowlingBall, at, Quaternion.LookRotation(flat));
            if (ball == null || !ball.TryGetComponent(out BowlingBall bowling)) return false;
            bowling.Roll(_body, flat * _balance.rareItems.bowlingBall.rollSpeed);
            RareItemFx.Announce(ball.gameObject, RareFx.Roll, at, at);
            return true;
        }

        // Something other than the player's own body where the ball would appear (a wall right in front).
        private bool Blocked(Vector3 at)
        {
            int n = Physics.OverlapSphereNonAlloc(at, 0.3f, _overlaps, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++)
                if (_overlaps[i] != _body) return true;
            return false;
        }
    }
}
