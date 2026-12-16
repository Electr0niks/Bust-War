using BustWars.Core.Inventory;

namespace BustWars.Core.Tests;

public class InventoryTests
{
    private static PlayerInventory NewInventory() => new(5, 99);

    [Fact]
    public void Stackables_merge_into_one_slot()
    {
        PlayerInventory inv = NewInventory();
        inv.Add(ItemIds.Plank, 4);
        inv.Add(ItemIds.Plank, 4);
        Assert.Equal(new ItemStack(ItemIds.Plank, 8).ToString(), inv[0].ToString());
        Assert.True(inv[1].IsEmpty);
    }

    [Fact]
    public void Weapons_take_one_slot_each()
    {
        PlayerInventory inv = NewInventory();
        Assert.Equal(2, inv.Add(ItemIds.Mallet, 2));
        Assert.Equal(1, inv[0].Count);
        Assert.Equal(1, inv[1].Count);
    }

    [Fact]
    public void Stacks_overflow_into_a_new_slot_past_the_limit()
    {
        PlayerInventory inv = NewInventory();
        inv.Add(ItemIds.Gold, 120);
        Assert.Equal(99, inv[0].Count);
        Assert.Equal(21, inv[1].Count);
        Assert.Equal(120, inv.CountOf(ItemIds.Gold));
    }

    [Fact]
    public void Full_inventory_leaves_the_rest_on_the_ground()
    {
        PlayerInventory inv = NewInventory();
        inv.Add(ItemIds.Bat, 1);
        inv.Add(ItemIds.Mallet, 1);
        inv.Add(ItemIds.Bow, 1);
        inv.Add(ItemIds.Pickaxe, 1);
        inv.Add(ItemIds.Gold, 98);
        Assert.Equal(0, inv.Add(ItemIds.Crate, 1));
        Assert.Equal(1, inv.Add(ItemIds.Gold, 5)); // only room for one more coin
    }

    [Fact]
    public void Drop_takes_one_unit_from_the_selected_slot()
    {
        PlayerInventory inv = NewInventory();
        inv.Add(ItemIds.Brick, 3);
        Assert.Equal(ItemIds.Brick, inv.TakeOneFromSelected());
        Assert.Equal(2, inv.Selected.Count);
        inv.Select(4);
        Assert.Null(inv.TakeOneFromSelected());
    }

    [Fact]
    public void Scroll_wraps_around()
    {
        PlayerInventory inv = NewInventory();
        inv.Scroll(-1);
        Assert.Equal(4, inv.SelectedIndex);
        inv.Scroll(2);
        Assert.Equal(1, inv.SelectedIndex);
    }

    [Fact]
    public void Death_drops_every_stack_and_void_loses_everything()
    {
        PlayerInventory inv = NewInventory();
        inv.Add(ItemIds.Gold, 30);
        inv.Add(ItemIds.Mallet, 1);
        List<ItemStack> dropped = inv.DropAll();
        Assert.Equal(2, dropped.Count);
        Assert.Equal(0, inv.CountOf(ItemIds.Gold));

        inv.Add(ItemIds.Gold, 30);
        inv.Clear();
        Assert.Equal(0, inv.CountOf(ItemIds.Gold));
    }

    [Fact]
    public void Shop_checks_gold_and_room()
    {
        PlayerInventory inv = NewInventory();
        inv.Add(ItemIds.Gold, 10);
        Assert.False(ShopRules.TryBuy(inv, ItemIds.Mallet, 1, 25));
        Assert.True(ShopRules.TryBuy(inv, ItemIds.Bat, 1, 10));
        Assert.Equal(0, inv.CountOf(ItemIds.Gold));
        Assert.Equal(1, inv.CountOf(ItemIds.Bat));
    }

    [Fact]
    public void Spending_all_gold_frees_its_slot_for_the_purchase()
    {
        PlayerInventory inv = NewInventory();
        inv.Add(ItemIds.Bat, 1);
        inv.Add(ItemIds.Bow, 1);
        inv.Add(ItemIds.Pickaxe, 1);
        inv.Add(ItemIds.Plank, 4);
        inv.Add(ItemIds.Gold, 25);
        Assert.True(ShopRules.TryBuy(inv, ItemIds.Mallet, 1, 25));
        Assert.Equal(1, inv.CountOf(ItemIds.Mallet));
    }

    [Fact]
    public void A_client_copy_matches_the_host_slot_by_slot()
    {
        PlayerInventory host = NewInventory();
        host.Add(ItemIds.Crate, 3);
        host.Select(3);
        host.Add(ItemIds.Brick, 5);
        PlayerInventory client = NewInventory();
        for (int i = 0; i < host.SlotCount; i++) client.SetSlot(i, host[i].ItemId, host[i].Count);
        for (int i = 0; i < host.SlotCount; i++)
        {
            Assert.Equal(host[i].ItemId, client[i].ItemId);
            Assert.Equal(host[i].Count, client[i].Count);
        }
    }

    [Fact]
    public void SetSlot_clamps_the_count_and_ignores_bad_indexes()
    {
        PlayerInventory inv = NewInventory();
        inv.SetSlot(0, ItemIds.Crate, 500);
        Assert.Equal(inv.MaxStack, inv[0].Count);
        inv.SetSlot(1, ItemIds.Crate, 0);
        Assert.True(inv[1].IsEmpty);
        inv.SetSlot(99, ItemIds.Crate, 1);
        inv.SetSlot(-1, ItemIds.Crate, 1);
        Assert.Equal(inv.MaxStack, inv.CountOf(ItemIds.Crate));
    }

    [Fact]
    public void The_purse_takes_gold_and_nothing_else()
    {
        var inv = new PlayerInventory(5, 99, purse: true);
        Assert.Equal(6, inv.SlotCount);
        inv.Add(ItemIds.Gold, 12);
        Assert.Equal(12, inv[5].Count);
        Assert.True(inv[0].IsEmpty);
        Assert.Equal(5, inv.Add(ItemIds.Mallet, 6)); // the purse stays closed to weapons
        Assert.Equal(0, inv.SpaceFor(ItemIds.Plank, 1));
        Assert.Equal(87, inv.SpaceFor(ItemIds.Gold, 200));
    }

    [Fact]
    public void Gold_past_a_full_purse_uses_the_other_slots_and_is_spent_first()
    {
        var inv = new PlayerInventory(5, 99, purse: true);
        inv.Add(ItemIds.Gold, 120);
        Assert.Equal(21, inv[0].Count);
        Assert.True(inv.TryRemove(ItemIds.Gold, 30));
        Assert.True(inv[0].IsEmpty);
        Assert.Equal(90, inv[5].Count);
    }

    [Fact]
    public void A_copy_keeps_the_purse()
    {
        var inv = new PlayerInventory(1, 99, purse: true);
        inv.Add(ItemIds.Gold, 10);
        Assert.Equal(1, inv.Clone().PurseIndex);
        Assert.True(ShopRules.TryBuy(inv, ItemIds.Bat, 1, 10));
        Assert.False(ShopRules.CanBuy(inv, ItemIds.Bat, 1, 0));
    }
}
