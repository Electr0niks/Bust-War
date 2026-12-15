using BustWars.Game.Bust;
using BustWars.Game.Combat;
using BustWars.Game.Inventory;
using FishNet.Connection;
using FishNet.Object;
using UnityEngine;

namespace BustWars.Game.Network
{
    /// <summary>
    /// M2: what a player asks of the host. The local player's scripts call the Request methods; the host
    /// runs the same rules as offline (the Authority methods), sends the resulting inventory back to the
    /// owner, and tells every machine what to show. Clients never change the world themselves.
    /// </summary>
    public sealed class PlayerActions : NetworkBehaviour
    {
        private PlayerInventoryHolder _holder;
        private ItemThrower _thrower;
        private HandAttack _hand;
        private Core.Config.BalanceConfig _balance;
        private float _punchReadyAt;

        private void Awake()
        {
            _balance = Config.BalanceLoader.Current;
            _holder = GetComponent<PlayerInventoryHolder>();
            _thrower = GetComponent<ItemThrower>();
            _hand = GetComponent<HandAttack>();
        }

        public override void OnStartServer()
        {
            base.OnStartServer();
            _holder.Denied += OnDeniedOnServer;
        }

        public override void OnStopServer()
        {
            base.OnStopServer();
            _holder.Denied -= OnDeniedOnServer;
        }

        // ---- Requests from the local player ----

        public void RequestPickUp(WorldItem item, int selected)
        {
            if (item.TryGetComponent(out NetworkObject nob)) PickUpRpc(nob, selected);
        }

        public void RequestDrop(int selected, Vector3 lookDirection) => DropRpc(selected, lookDirection);

        public void RequestThrow(int selected, Vector3 eye, Vector3 dir, Vector3 velocity, float charge) =>
            ThrowRpc(selected, eye, dir, velocity, charge);

        public void RequestPunch(Vector3 eye, Vector3 dir, Vector3 velocity) => PunchRpc(eye, dir, velocity);

        // ---- Run on the host ----

        [ServerRpc]
        private void PickUpRpc(NetworkObject item, int selected)
        {
            if (item == null || !item.TryGetComponent(out WorldItem worldItem)) return;
            SendInventory(_holder.AuthorityPickUp(worldItem, selected));
        }

        [ServerRpc]
        private void DropRpc(int selected, Vector3 lookDirection)
        {
            _holder.AuthorityDrop(selected, lookDirection);
            SendInventory(-1);
        }

        [ServerRpc]
        private void ThrowRpc(int selected, Vector3 eye, Vector3 dir, Vector3 velocity, float charge)
        {
            // The eyes must be where the player is: a client cannot throw from across the map.
            if (!InReach(eye, Net_.maxActionReachM)) return;
            if (!_thrower.AuthorityThrow(selected, eye, dir, velocity, charge))
                _holder.OnRefused("throw.blocked"); // sent to the owner by OnDeniedOnServer
            SendInventory(-1);
        }

        [ServerRpc]
        private void PunchRpc(Vector3 eye, Vector3 dir, Vector3 velocity)
        {
            if (!InReach(eye, Net_.maxActionReachM)) return;
            // The host checks the hand's cooldown too (with a little network jitter allowed).
            float now = Time.time;
            if (now < _punchReadyAt - Net_.cooldownToleranceSec) return;
            _punchReadyAt = now + _balance.weapons.hand.cooldownSec;
            bool hit = _hand.AuthorityPunch(eye, dir, velocity, out Vector3 point);
            PunchFeedbackRpc(hit, point);
        }

        private bool InReach(Vector3 point, float reachM) => (point - transform.position).sqrMagnitude <= reachM * reachM;

        private Core.Config.NetworkConfig Net_ => _balance.network;

        private void SendInventory(int filledSlot)
        {
            var inv = _holder.Inventory;
            var ids = new string[inv.SlotCount];
            var counts = new int[inv.SlotCount];
            for (int i = 0; i < inv.SlotCount; i++)
            {
                ids[i] = inv[i].ItemId ?? string.Empty;
                counts[i] = inv[i].Count;
            }
            InventoryRpc(Owner, ids, counts, filledSlot);
        }

        /// <summary>Host: sends the owner its inventory after a change made by the rules (death, purchase...).</summary>
        public void SendInventoryToOwner()
        {
            if (IsServerInitialized && !IsOwner) SendInventory(-1);
        }

        private void OnDeniedOnServer(string reasonKey)
        {
            if (!IsOwner) DeniedRpc(Owner, reasonKey); // the host's own player already showed it
        }

        // ---- Shown on the clients ----

        [TargetRpc]
        private void InventoryRpc(NetworkConnection conn, string[] ids, int[] counts, int filledSlot)
        {
            if (IsServerInitialized) return; // the host already holds the real inventory
            _holder.ApplySnapshot(ids, counts);
            _holder.OnContentsChanged(filledSlot);
        }

        [TargetRpc]
        private void DeniedRpc(NetworkConnection conn, string reasonKey)
        {
            if (!IsServerInitialized) _holder.OnRefused(reasonKey);
        }

        [ObserversRpc]
        private void PunchFeedbackRpc(bool hit, Vector3 point) => _hand.PlayFeedback(hit, point, IsOwner);
    }
}
