using BustWars.Core.Config;
using BustWars.Core.Inventory;
using BustWars.Game.Combat;
using BustWars.Game.Config;
using BustWars.Game.Inventory;
using BustWars.Game.Network;
using UnityEngine;

namespace BustWars.Game.Economy
{
    /// <summary>
    /// M3 step 3: a player's gold (GDD section 8). Where the rules run (offline or host): coins are picked up
    /// just by walking over them (first come, first served, enemies included), and each player starts with
    /// the starting stock (match.startGoldPerPlayer, match.startPlanksPerPlayer). Gold is a normal hotbar
    /// stack: it can be dropped (G) for a teammate.
    /// </summary>
    public sealed class PlayerWallet : MonoBehaviour
    {
        private const float ScanIntervalSec = 0.05f;
        private const float StartStockDelaySec = 1f; // the owner's client is ready to receive its inventory

        [SerializeField] private PlayerInventoryHolder holder;

        private BalanceConfig _balance;
        private PlayerVitals _vitals;
        private PlayerActions _actions;
        private float _nextScan;
        private float _startStockAt;
        private bool _startStockGiven;

        private void Awake()
        {
            _balance = BalanceLoader.Current;
            if (_balance == null || holder == null) { enabled = false; return; }
            _vitals = GetComponent<PlayerVitals>();
            _actions = GetComponent<PlayerActions>();
            _startStockAt = Time.time + StartStockDelaySec;
        }

        public int Gold => holder.Inventory != null ? holder.Inventory.CountOf(ItemIds.Gold) : 0;

        private void Update()
        {
            if (!Net.HasAuthority || holder.Inventory == null) return;
            if (Net.IsOnline && (_actions == null || !_actions.IsSpawned)) return;
            if (!_startStockGiven && Time.time >= _startStockAt) AuthorityGiveStartStock();
            if (Time.time < _nextScan || (_vitals != null && _vitals.IsDead)) return;
            _nextScan = Time.time + ScanIntervalSec;
            CollectCoins();
        }

        /// <summary>Rules: the starting gold and planks (on arrival, and again at a rematch).</summary>
        public void AuthorityGiveStartStock()
        {
            _startStockGiven = true;
            int gold = holder.Inventory.Add(ItemIds.Gold, _balance.match.startGoldPerPlayer);
            int planks = holder.Inventory.Add(ItemIds.Plank, _balance.match.startPlanksPerPlayer);
            if (gold + planks == 0) return;
            Changed(-1);
        }

        // Every coin close to the body goes into the hotbar (as many as fit).
        private void CollectCoins()
        {
            float r = _balance.economy.coinPickupRadiusM;
            Vector3 body = transform.position + Vector3.up * 0.9f;
            var items = WorldItem.Active;
            for (int i = items.Count - 1; i >= 0; i--)
            {
                WorldItem coin = items[i];
                if (coin.ItemId != ItemIds.Gold || !coin.enabled) continue;
                if ((coin.transform.position - body).sqrMagnitude > r * r) continue;
                int added = holder.Inventory.Add(ItemIds.Gold, coin.Count);
                if (added == 0) return; // no room: the coins stay for someone else
                Match.MatchStats.GoldCollected(_vitals, added);
                if (added < coin.Count) coin.Count -= added;
                else if (Net.IsOnline) Net.Despawn(coin.gameObject);
                else PickupFlight.Begin(coin, transform);
                Changed(SlotOfGold());
            }
        }

        private int SlotOfGold()
        {
            var inv = holder.Inventory;
            for (int i = 0; i < inv.SlotCount; i++)
                if (inv[i].ItemId == ItemIds.Gold) return i;
            return -1;
        }

        private void Changed(int filledSlot)
        {
            holder.OnContentsChanged(filledSlot);
            if (Net.IsOnline && _actions != null) _actions.SendInventoryToOwner(filledSlot);
        }
    }
}
