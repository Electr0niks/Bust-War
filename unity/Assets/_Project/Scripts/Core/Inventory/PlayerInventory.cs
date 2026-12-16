using System;
using System.Collections.Generic;

namespace BustWars.Core.Inventory
{
    /// <summary>One inventory slot: an item id and a quantity. Empty when Count is 0.</summary>
    public readonly struct ItemStack
    {
        // Property, not a static field: keeps Core free of Unity's statics-cleanup attribute (UAL0010).
        public static ItemStack Empty => default;

        public readonly string ItemId;
        public readonly int Count;

        public ItemStack(string itemId, int count)
        {
            ItemId = count > 0 ? itemId : null;
            Count = count > 0 ? count : 0;
        }

        public bool IsEmpty => Count == 0;
        public override string ToString() => IsEmpty ? "(empty)" : $"{ItemId} x{Count}";
    }

    /// <summary>
    /// Host-side hotbar (GDD section 4): fixed slots, stackables merge up to maxStack,
    /// weapons take one slot each, and an extra last slot (the purse) only takes gold. Stored items are data only, never physics objects.
    /// </summary>
    public sealed class PlayerInventory
    {
        private readonly ItemStack[] _slots;

        public PlayerInventory(int slotCount, int maxStack, bool purse = false)
        {
            if (slotCount <= 0) throw new ArgumentOutOfRangeException(nameof(slotCount));
            if (maxStack <= 0) throw new ArgumentOutOfRangeException(nameof(maxStack));
            _slots = new ItemStack[slotCount + (purse ? 1 : 0)];
            PurseIndex = purse ? slotCount : -1;
            MaxStack = maxStack;
        }

        /// <summary>Every slot, the purse included.</summary>
        public int SlotCount => _slots.Length;
        /// <summary>The slot that only takes gold, -1 without one. Gold past a full purse goes to the other slots.</summary>
        public int PurseIndex { get; }
        public int MaxStack { get; }
        public int SelectedIndex { get; private set; }
        public ItemStack Selected => _slots[SelectedIndex];

        public ItemStack this[int index] => _slots[index];

        public void Select(int index)
        {
            if (index >= 0 && index < _slots.Length) SelectedIndex = index;
        }

        /// <summary>Mouse wheel: step forward or backward, wrapping around.</summary>
        public void Scroll(int steps)
        {
            int n = _slots.Length;
            SelectedIndex = ((SelectedIndex + steps) % n + n) % n;
        }

        public int CountOf(string itemId)
        {
            int total = 0;
            foreach (ItemStack s in _slots)
            {
                if (s.ItemId == itemId) total += s.Count;
            }
            return total;
        }

        /// <summary>How many of <paramref name="count"/> would fit right now.</summary>
        public int SpaceFor(string itemId, int count)
        {
            int fit = 0;
            bool stackable = ItemIds.IsStackable(itemId);
            for (int i = 0; i < _slots.Length; i++)
            {
                if (fit >= count) break;
                if (!Takes(i, itemId)) continue;
                ItemStack s = _slots[i];
                if (s.IsEmpty) fit += stackable ? MaxStack : 1;
                else if (stackable && s.ItemId == itemId) fit += MaxStack - s.Count;
            }
            return System.Math.Min(fit, count);
        }

        /// <summary>
        /// Adds items: existing stacks of the same id first, then the first free slots.
        /// Returns how many were added (the rest stays on the ground).
        /// </summary>
        public int Add(string itemId, int count)
        {
            if (string.IsNullOrEmpty(itemId) || count <= 0) return 0;
            int remaining = count;
            if (itemId == ItemIds.Gold && PurseIndex >= 0)
            {
                int moved = System.Math.Min(remaining, MaxStack - _slots[PurseIndex].Count);
                _slots[PurseIndex] = new ItemStack(itemId, _slots[PurseIndex].Count + moved);
                remaining -= moved;
            }

            if (ItemIds.IsStackable(itemId))
            {
                for (int i = 0; i < _slots.Length && remaining > 0; i++)
                {
                    if (_slots[i].ItemId != itemId) continue;
                    int moved = System.Math.Min(remaining, MaxStack - _slots[i].Count);
                    _slots[i] = new ItemStack(itemId, _slots[i].Count + moved);
                    remaining -= moved;
                }
            }

            for (int i = 0; i < _slots.Length && remaining > 0; i++)
            {
                if (!_slots[i].IsEmpty || !Takes(i, itemId)) continue;
                int moved = ItemIds.IsStackable(itemId) ? System.Math.Min(remaining, MaxStack) : 1;
                _slots[i] = new ItemStack(itemId, moved);
                remaining -= moved;
            }

            return count - remaining;
        }

        private bool Takes(int slot, string itemId) => slot != PurseIndex || itemId == ItemIds.Gold;

        /// <summary>Removes items across stacks (e.g. paying gold). All or nothing.</summary>
        public bool TryRemove(string itemId, int count)
        {
            if (count <= 0) return true;
            if (CountOf(itemId) < count) return false;
            int remaining = count;
            int last = PurseIndex >= 0 ? PurseIndex - 1 : _slots.Length - 1;
            for (int n = last + 1; n >= 0 && remaining > 0; n--)
            {
                int i = n > 0 ? n - 1 : PurseIndex; // the purse last: spending frees the other slots first
                if (i < 0) continue;
                if (_slots[i].ItemId != itemId) continue;
                int taken = System.Math.Min(remaining, _slots[i].Count);
                _slots[i] = new ItemStack(itemId, _slots[i].Count - taken);
                remaining -= taken;
            }
            return true;
        }

        /// <summary>Takes one unit from the selected slot (drop with G, throw, place). Null if empty.</summary>
        public string TakeOneFromSelected()
        {
            ItemStack s = _slots[SelectedIndex];
            if (s.IsEmpty) return null;
            _slots[SelectedIndex] = new ItemStack(s.ItemId, s.Count - 1);
            return s.ItemId;
        }

        /// <summary>Death by damage: everything drops; each stack keeps its quantity.</summary>
        public List<ItemStack> DropAll()
        {
            var dropped = new List<ItemStack>();
            for (int i = 0; i < _slots.Length; i++)
            {
                if (!_slots[i].IsEmpty) dropped.Add(_slots[i]);
                _slots[i] = ItemStack.Empty;
            }
            return dropped;
        }

        /// <summary>Fall into the void: everything is lost.</summary>
        public void Clear()
        {
            for (int i = 0; i < _slots.Length; i++) _slots[i] = ItemStack.Empty;
        }

        /// <summary>
        /// Overwrites one slot (a client copying the host's inventory). The count is clamped to 0..MaxStack;
        /// an out-of-range index is ignored.
        /// </summary>
        public void SetSlot(int index, string itemId, int count)
        {
            if (index < 0 || index >= _slots.Length) return;
            int c = count < 0 ? 0 : count > MaxStack ? MaxStack : count;
            _slots[index] = new ItemStack(itemId, c);
        }

        public PlayerInventory Clone()
        {
            var copy = new PlayerInventory(PurseIndex >= 0 ? PurseIndex : _slots.Length, MaxStack, PurseIndex >= 0);
            Array.Copy(_slots, copy._slots, _slots.Length);
            copy.SelectedIndex = SelectedIndex;
            return copy;
        }
    }
}
