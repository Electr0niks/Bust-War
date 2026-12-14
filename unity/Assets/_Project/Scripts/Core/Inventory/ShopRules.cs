namespace BustWars.Core.Inventory
{
    /// <summary>Buying at the base counter (GDD section 8): pay gold, item goes to the hotbar.</summary>
    public static class ShopRules
    {
        /// <summary>
        /// True when the player has the gold and room for the items. Paying may free the gold
        /// slot, so the check is done on a copy with the gold already removed.
        /// </summary>
        public static bool CanBuy(PlayerInventory inventory, string itemId, int count, int price)
        {
            PlayerInventory trial = inventory.Clone();
            if (!trial.TryRemove(ItemIds.Gold, price)) return false;
            return trial.SpaceFor(itemId, count) == count;
        }

        public static bool TryBuy(PlayerInventory inventory, string itemId, int count, int price)
        {
            if (!CanBuy(inventory, itemId, count, price)) return false;
            inventory.TryRemove(ItemIds.Gold, price);
            inventory.Add(itemId, count);
            return true;
        }
    }
}
