using System;
using BustWars.Core.Config;
using BustWars.Core.Inventory;
using BustWars.Game.Audio;
using BustWars.Game.Config;
using BustWars.Game.Player;
using UnityEngine;

namespace BustWars.Game.Inventory
{
    /// <summary>
    /// M1 step 5: the player's hotbar. Rules live in Core.Inventory.PlayerInventory; this script reads the
    /// keys (E pick up, 1-5 and wheel select, G drop one) and spawns or removes the world objects.
    /// </summary>
    public sealed class PlayerInventoryHolder : MonoBehaviour
    {
        [SerializeField] private PlayerInputReader input;
        [SerializeField] private Transform view;
        [SerializeField] private ItemCatalog catalog;
        [SerializeField] private LayerMask pickupMask = ~0;

        private ItemsConfig _items;
        private CharacterController _body;

        public PlayerInventory Inventory { get; private set; }
        public ItemCatalog Catalog => catalog;

        /// <summary>Contents or selection changed.</summary>
        public event Action Changed;
        /// <summary>A slot received items (hotbar pulse).</summary>
        public event Action<int> SlotFilled;
        /// <summary>An action was refused, with the text key of the reason.</summary>
        public event Action<string> Denied;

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
            Inventory = new PlayerInventory(balance.player.inventorySlots, balance.player.maxStack);
            _body = GetComponent<CharacterController>();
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
            if (input.InteractPressed) TryPickUp();
            if (input.DropPressed) DropOne();
        }

        private void Select(int index)
        {
            if (index == Inventory.SelectedIndex) return;
            Inventory.Select(index);
            Changed?.Invoke();
        }

        /// <summary>The world item under the crosshair within pickup range, if any.</summary>
        public WorldItem ItemUnderCrosshair()
        {
            if (!Physics.Raycast(view.position, view.forward, out RaycastHit hit, _items.pickupRangeM, pickupMask,
                    QueryTriggerInteraction.Ignore))
                return null;
            return hit.collider.GetComponentInParent<WorldItem>();
        }

        private void TryPickUp()
        {
            WorldItem item = ItemUnderCrosshair();
            if (item == null) return;

            int added = Inventory.Add(item.ItemId, 1);
            if (added == 0)
            {
                SfxPlayer.Play2D(Sfx.Denied, 0.6f);
                Denied?.Invoke("shop.inventoryFull");
                return;
            }

            SfxPlayer.Play2D(Sfx.Pop, 0.8f);
            int filled = SlotHolding(item.ItemId);
            PickupFlight.Begin(item, view);
            Changed?.Invoke();
            if (filled >= 0) SlotFilled?.Invoke(filled);
        }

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
            string id = Inventory.TakeOneFromSelected();
            if (id == null) return;
            Vector3 flatForward = Vector3.ProjectOnPlane(view.forward, Vector3.up).normalized;
            Vector3 at = transform.position + Vector3.up * 1.0f + flatForward * _items.dropForwardM;
            WorldItem spawned = Spawn(id, at, Quaternion.LookRotation(flatForward));
            if (spawned != null && _body != null) spawned.Throw(_body, flatForward * _items.dropSpeed, Vector3.zero);
            SfxPlayer.PlayAt(Sfx.Plop, at, 0.7f);
            Changed?.Invoke();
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

        public WorldItem Spawn(string itemId, Vector3 position, Quaternion rotation)
        {
            if (!catalog.TryGet(itemId, out ItemCatalog.Entry entry) || entry.prefab == null)
            {
                Debug.LogError($"PlayerInventoryHolder: no prefab for '{itemId}' in the catalog.", this);
                return null;
            }
            return Instantiate(entry.prefab, position, rotation);
        }
    }
}
