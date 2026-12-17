using System;
using BustWars.Core.Config;
using BustWars.Core.Inventory;
using BustWars.Game.Audio;
using BustWars.Game.Combat;
using BustWars.Game.Config;
using BustWars.Game.Network;
using BustWars.Game.Player;
using UnityEngine;

namespace BustWars.Game.Inventory
{
    /// <summary>
    /// M1 step 5: the player's hotbar. Rules live in Core.Inventory.PlayerInventory; this script reads the
    /// keys (E pick up, 1-6 and wheel select, G drop one) and spawns or removes the world objects.
    /// M2: "Authority..." methods run the rules (offline or on the host); online, the local player's keys
    /// become requests to the host (PlayerActions), which sends the resulting inventory back.
    /// </summary>
    public sealed class PlayerInventoryHolder : MonoBehaviour
    {
        [SerializeField] private PlayerInputReader input;
        [SerializeField] private Transform view;
        [SerializeField] private ItemCatalog catalog;
        [SerializeField] private LayerMask pickupMask = ~0;

        private ItemsConfig _items;
        private CharacterController _body;
        private PlayerActions _actions; // online only: the requests sent to the host

        public PlayerInventory Inventory { get; private set; }
        public ItemCatalog Catalog => catalog;

        /// <summary>Contents or selection changed.</summary>
        public event Action Changed;
        /// <summary>A slot received items (hotbar pulse).</summary>
        public event Action<int> SlotFilled;
        /// <summary>An action was refused, with the text key of the reason.</summary>
        public event Action<string> Denied;

        private PlayerVitals _vitals;
        private float _nextPickupAt;

        private void Awake()
        {
            BalanceConfig balance = BalanceLoader.Current;
            if (balance == null || catalog == null || view == null)
            {
                Debug.LogError("PlayerInventoryHolder: needs a BalanceLoader, a catalog and the view transform.", this);
                enabled = false;
                return;
            }
            _items = balance.items;
            Inventory = new PlayerInventory(balance.player.inventorySlots, balance.player.maxStack, balance.player.goldSlot);
            _body = GetComponent<CharacterController>();
            _actions = GetComponent<PlayerActions>();
            _vitals = GetComponent<PlayerVitals>();
        }

        private void Update()
        {
            int slot = input.SlotPressed;
            if (slot >= 0 && slot < Inventory.SlotCount) Select(slot);
            int scroll = input.ScrollSteps;
            if (scroll != 0)
            {
                Inventory.Scroll(scroll);
                Changed?.Invoke();
            }
            if (_vitals != null && _vitals.IsDead) return; // knocked out: hands empty until back
            if (input.InteractPressed || (input.InteractHeld && Time.time >= _nextPickupAt)) TryPickUp();
            if (input.DropPressed) DropOne();
        }

        private void Select(int index)
        {
            if (index == Inventory.SelectedIndex) return;
            Inventory.Select(index);
            Changed?.Invoke();
        }

        /// <summary>
        /// The world item E would pick up: the one under the crosshair, else the one closest to the line of sight,
        /// else one lying at the feet, so objects can be taken without stopping.
        /// </summary>
        public WorldItem ItemInReach()
        {
            if (Physics.Raycast(view.position, view.forward, out RaycastHit hit, _items.pickupRangeM, pickupMask,
                    QueryTriggerInteraction.Ignore))
            {
                var aimed = hit.collider.GetComponentInParent<WorldItem>();
                if (aimed != null) return aimed;
            }

            WorldItem best = null;
            float bestScore = float.MaxValue;
            var items = WorldItem.Active;
            for (int i = 0; i < items.Count; i++)
            {
                WorldItem item = items[i];
                if (item == null || !item.enabled || item.Locked || item.ItemId == ItemIds.Gold) continue; // gold comes by itself
                Vector3 at = item.transform.position;
                float nearFeet = (at - transform.position).magnitude;
                if (nearFeet > _items.pickupRangeM + _items.pickupAimRadiusM) continue;
                float along = Vector3.Dot(at - view.position, view.forward);
                float offAim = along > 0f ? Vector3.Distance(at, view.position + view.forward * along) : float.MaxValue;
                float score = offAim <= _items.pickupAimRadiusM ? offAim
                    : nearFeet <= _items.pickupNearM ? _items.pickupAimRadiusM + nearFeet : float.MaxValue; // aim first
                if (score >= bestScore || !InSight(item, at)) continue;
                best = item;
                bestScore = score;
            }
            return best;
        }

        // No picking up through a wall.
        private bool InSight(WorldItem item, Vector3 at) =>
            !Physics.Linecast(view.position, at, out RaycastHit hit, pickupMask, QueryTriggerInteraction.Ignore)
            || hit.collider.GetComponentInParent<WorldItem>() != null || hit.collider.transform.IsChildOf(transform);

        // Local player's key: offline the rules run here, online the host is asked.
        private void TryPickUp()
        {
            _nextPickupAt = Time.time + _items.pickupRepeatSec;
            WorldItem item = ItemInReach();
            if (item == null) return;
            if (Net.IsOnline) { _actions.RequestPickUp(item, Inventory.SelectedIndex); return; }
            AuthorityPickUp(item, Inventory.SelectedIndex);
        }

        /// <summary>
        /// Rules of a pickup (offline or on the host): checks range and room, adds the item, removes it from
        /// the world. Returns the slot that received it, or -1 when refused.
        /// </summary>
        public int AuthorityPickUp(WorldItem item, int selected)
        {
            if (item == null || !item.enabled || item.Locked || (_vitals != null && _vitals.IsDead)) return -1;
            float reach = _items.pickupRangeM + 1f; // tolerance for latency and the eye offset
            if ((item.transform.position - view.position).sqrMagnitude > reach * reach) return -1;
            Inventory.Select(selected);

            int added = Inventory.Add(item.ItemId, item.Count);
            if (added == 0)
            {
                OnRefused("shop.inventoryFull");
                return -1;
            }
            int filled = SlotHolding(item.ItemId);
            if (added < item.Count) item.Count -= added; // a dropped stack: the rest stays on the ground
            else if (Net.IsOnline) Net.Despawn(item.gameObject);
            else PickupFlight.Begin(item, view);
            OnContentsChanged(filled);
            return filled;
        }

        /// <summary>Feedback of an accepted pickup or drop on the local player (pop, slot pulse, refresh).</summary>
        public void OnContentsChanged(int filledSlot)
        {
            if (filledSlot >= 0 && IsLocalPlayer)
            {
                bool gold = filledSlot < Inventory.SlotCount && Inventory[filledSlot].ItemId == ItemIds.Gold;
                if (gold) SfxPlayer.Play2D(Sfx.Coin, 0.6f); // gold has its own clink, heard on every coin
                else SfxPlayer.Play2D(Sfx.Pop, 0.8f);
            }
            Changed?.Invoke();
            if (filledSlot >= 0) SlotFilled?.Invoke(filledSlot);
        }

        /// <summary>A refused action, with the text key of the reason (shown and heard by the local player).</summary>
        public void OnRefused(string reasonKey)
        {
            if (IsLocalPlayer) SfxPlayer.Play2D(Sfx.Denied, 0.6f);
            Denied?.Invoke(reasonKey);
        }

        /// <summary>Client: copies the host's inventory, slot by slot.</summary>
        public void ApplySnapshot(string[] ids, int[] counts)
        {
            for (int i = 0; i < Inventory.SlotCount && i < ids.Length; i++)
                Inventory.SetSlot(i, string.IsNullOrEmpty(ids[i]) ? null : ids[i], counts[i]);
        }

        private bool IsLocalPlayer => isActiveAndEnabled;

        // Slot that holds the item after a pickup: the selected one when it has it, else the first match.
        private int SlotHolding(string itemId)
        {
            if (Inventory.Selected.ItemId == itemId) return Inventory.SelectedIndex;
            for (int i = 0; i < Inventory.SlotCount; i++)
                if (Inventory[i].ItemId == itemId) return i;
            return -1;
        }

        private void DropOne()
        {
            if (Inventory.Selected.IsEmpty) return;
            if (Net.IsOnline) { _actions.RequestDrop(Inventory.SelectedIndex, view.forward); return; }
            AuthorityDrop(Inventory.SelectedIndex, view.forward);
        }

        /// <summary>Rules of a drop (offline or on the host): one of the selected item, in front of the player.</summary>
        public void AuthorityDrop(int selected, Vector3 lookDirection)
        {
            if (_vitals != null && _vitals.IsDead) return;
            Inventory.Select(selected);
            string id = Inventory.TakeOneFromSelected();
            if (id == null) return;
            Vector3 flatForward = Vector3.ProjectOnPlane(lookDirection, Vector3.up).normalized;
            if (flatForward.sqrMagnitude < 0.01f) flatForward = transform.forward;
            Vector3 at = transform.position + Vector3.up * 1.0f + flatForward * _items.dropForwardM;
            WorldItem spawned = Spawn(id, at, Quaternion.LookRotation(flatForward));
            if (spawned != null && _body != null) spawned.Throw(_body, flatForward * _items.dropSpeed, Vector3.zero);
            SfxPlayer.PlayAt(Sfx.Plop, at, 0.7f);
            OnContentsChanged(-1);
        }

        /// <summary>Takes one of the selected item if it can be thrown; null otherwise.</summary>
        public string TakeSelectedThrowable()
        {
            string id = Inventory.Selected.ItemId;
            if (id == null || !ItemIds.IsThrowable(id)) return null;
            string taken = Inventory.TakeOneFromSelected();
            Changed?.Invoke();
            return taken;
        }

        /// <summary>A whole stack as one object (death drop). Items without a world prefab yet are skipped.</summary>
        public WorldItem SpawnStack(string itemId, int count, Vector3 position)
        {
            if (!catalog.TryGet(itemId, out ItemCatalog.Entry entry) || entry.prefab == null) return null;
            WorldItem item = Net.Spawn(entry.prefab, position, Quaternion.identity);
            if (item != null) item.Count = count;
            return item;
        }

        public GameObject PrefabOf(string itemId) =>
            catalog.TryGet(itemId, out ItemCatalog.Entry entry) && entry.prefab != null ? entry.prefab.gameObject : null;

        public WorldItem Spawn(string itemId, Vector3 position, Quaternion rotation)
        {
            if (!catalog.TryGet(itemId, out ItemCatalog.Entry entry) || entry.prefab == null)
            {
                Debug.LogError($"PlayerInventoryHolder: no prefab for '{itemId}' in the catalog.", this);
                return null;
            }
            WorldItem spawned = Net.Spawn(entry.prefab, position, rotation);
            if (spawned != null) spawned.Count = 1; // pooled objects keep old values
            return spawned;
        }
    }
}
