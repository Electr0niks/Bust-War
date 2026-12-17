using BustWars.Game.Bust;
using BustWars.Game.Combat;
using BustWars.Game.Inventory;
using FishNet.Connection;
using FishNet.Object;
using FishNet.Object.Synchronizing;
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
        private MeleeAttack _melee;
        private BowAttack _bow;
        private HeldItemView _heldView;
        private Economy.PlayerShopper _shopper;
        private RareItemUse _rare;
        private PlayerMagnet _magnet;
        private Building.PlayerBuilder _builder;
        private Core.Config.BalanceConfig _balance;
        private float _meleeReadyAt;
        private float _bowReadyAt;
        private readonly SyncVar<string> _held = new SyncVar<string>(string.Empty);

        /// <summary>What this player holds, as the host sees it (shown in the hands of other players).</summary>
        public string HeldItem => _held.Value;

        private void Awake()
        {
            _balance = Config.BalanceLoader.Current;
            _holder = GetComponent<PlayerInventoryHolder>();
            _thrower = GetComponent<ItemThrower>();
            _melee = GetComponent<MeleeAttack>();
            _bow = GetComponent<BowAttack>();
            _heldView = GetComponent<HeldItemView>();
            _shopper = GetComponent<Economy.PlayerShopper>();
            _rare = GetComponent<RareItemUse>();
            _magnet = GetComponent<PlayerMagnet>();
            _builder = GetComponent<Building.PlayerBuilder>();
        }

        public override void OnStartServer()
        {
            base.OnStartServer();
            _holder.Denied += OnDeniedOnServer;
            _holder.Changed += PublishHeld;
            PublishHeld();
        }

        public override void OnStopServer()
        {
            base.OnStopServer();
            _holder.Denied -= OnDeniedOnServer;
            _holder.Changed -= PublishHeld;
        }

        public override void OnStartClient()
        {
            base.OnStartClient();
            // The owner tells the host which slot is in hand, so everyone sees the right object.
            if (IsOwner) _holder.Changed += SendSelection;
        }

        public override void OnStopClient()
        {
            base.OnStopClient();
            _holder.Changed -= SendSelection;
        }

        private int _sentSelection = -1;

        private void SendSelection()
        {
            int slot = _holder.Inventory.SelectedIndex;
            if (slot == _sentSelection || IsServerInitialized) return; // the host's own player is already there
            _sentSelection = slot;
            SelectRpc(slot);
        }

        [ServerRpc]
        private void SelectRpc(int slot)
        {
            if (slot < 0 || slot >= _holder.Inventory.SlotCount) return;
            _holder.Inventory.Select(slot);
            PublishHeld();
        }

        // Host: the synced "in hand" value follows the host's copy of the inventory.
        private void PublishHeld()
        {
            if (!IsServerInitialized) return;
            string id = _holder.Inventory.Selected.ItemId ?? string.Empty;
            if (_held.Value != id) _held.Value = id;
        }

        // ---- Requests from the local player ----

        public void RequestPickUp(WorldItem item, int selected)
        {
            if (item.TryGetComponent(out NetworkObject nob)) PickUpRpc(nob, selected);
        }

        public void RequestDrop(int selected, Vector3 lookDirection) => DropRpc(selected, lookDirection);

        public void RequestThrow(int selected, Vector3 eye, Vector3 dir, Vector3 velocity, float charge, float lagSec, FlightGhost ghost) =>
            ThrowRpc(selected, eye, dir, velocity, charge, lagSec, Remember(ghost));

        public void RequestBuy(string articleId) => BuyRpc(articleId);

        public void RequestPlace(int slot, Vector3 position, float yawDeg) => PlaceRpc(slot, position, yawDeg);

        public void RequestUseRare(int slot, Vector3 lookDir) => UseRareRpc(slot, lookDir);

        /// <summary>Host: everyone sees this player's magnet switched on.</summary>
        public void AnnounceMagnet(float durationSec) => MagnetRpc(durationSec);

        public void RequestWindup(float windupSec) => WindupRpc(windupSec);

        /// <summary>A hit, with the player this machine saw it land on (none: scenery, or nothing).</summary>
        public void RequestMelee(int slot, Vector3 eye, Vector3 dir, Vector3 velocity, PlayerVitals target = null, float heightOnBody = 0f) =>
            MeleeRpc(slot, eye, dir, velocity, target != null ? target.GetComponent<NetworkObject>() : null, heightOnBody);

        public void RequestShoot(int slot, Vector3 eye, Vector3 dir, float charge, float lagSec, FlightGhost ghost) =>
            ShootRpc(slot, eye, dir, charge, lagSec, Remember(ghost));

        // Projectiles already shown here, waiting for the host's real one.
        private readonly System.Collections.Generic.Dictionary<int, FlightGhost> _ghosts = new System.Collections.Generic.Dictionary<int, FlightGhost>();
        private int _lastGhost;

        private int Remember(FlightGhost ghost)
        {
            _ghosts[++_lastGhost] = ghost;
            return _lastGhost;
        }

        [TargetRpc]
        private void LaunchedRpc(NetworkConnection conn, int ghostId, NetworkObject real)
        {
            if (!_ghosts.TryGetValue(ghostId, out FlightGhost ghost)) return;
            _ghosts.Remove(ghostId);
            if (ghost != null) ghost.Follow(real != null ? real.gameObject : null);
        }

        private void AnswerLaunch(int ghostId, Component real) =>
            LaunchedRpc(Owner, ghostId, real != null ? real.GetComponent<NetworkObject>() : null);

        // How late the shooter saw the others, as it says, within the limit.
        private float SeenLag(float lagSec) => IsOwner ? 0f : Mathf.Clamp(lagSec, 0.001f, Net_.projectileRewindSec);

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
        private void ThrowRpc(int selected, Vector3 eye, Vector3 dir, Vector3 velocity, float charge, float lagSec, int ghostId)
        {
            // The eyes must be where the player is: a client cannot throw from across the map.
            WorldItem thrown = InReach(eye, Net_.maxActionReachM) ? _thrower.AuthorityThrow(selected, eye, dir, velocity, charge, SeenLag(lagSec)) : null;
            AnswerLaunch(ghostId, thrown);
            if (thrown == null)
                _holder.OnRefused("throw.blocked"); // sent to the owner by OnDeniedOnServer
            SendInventory(-1);
        }

        [ServerRpc]
        private void UseRareRpc(int slot, Vector3 lookDir)
        {
            if (_rare != null && !_rare.AuthorityUse(slot, lookDir)) SendInventory(-1); // refused: resync the owner
        }

        [ServerRpc]
        private void PlaceRpc(int slot, Vector3 position, float yawDeg)
        {
            if (_builder != null && !_builder.AuthorityPlace(slot, position, yawDeg)) SendInventory(-1); // refused: resync the owner
        }

        [ObserversRpc]
        private void MagnetRpc(float durationSec)
        {
            if (_magnet != null) _magnet.PlayActive(durationSec);
        }

        [ServerRpc]
        private void BuyRpc(string articleId)
        {
            if (string.IsNullOrEmpty(articleId) || articleId.Length > 32) return;
            if (_shopper != null) _shopper.AuthorityBuy(articleId); // sends the inventory and the till itself
        }

        [ServerRpc]
        private void WindupRpc(float windupSec) => WindupObserversRpc(Mathf.Clamp(windupSec, 0f, 1f));

        [ServerRpc]
        private void MeleeRpc(int slot, Vector3 eye, Vector3 dir, Vector3 velocity, NetworkObject target, float heightOnBody)
        {
            if (!InReach(eye, Net_.maxActionReachM) || slot < 0 || slot >= _holder.Inventory.SlotCount) return;
            // The host checks the weapon's cooldown too (with a little network jitter allowed).
            float now = Time.time;
            if (now < _meleeReadyAt - Net_.cooldownToleranceSec) return;
            _meleeReadyAt = Mathf.Max(_meleeReadyAt, now - Net_.cooldownToleranceSec) + Core.Combat.WeaponRules.Melee(_balance, _holder.Inventory[slot].ItemId).cooldownSec;
            Vector3 point;
            string itemId;
            bool hit = IsOwner
                ? _melee.AuthorityMelee(slot, eye, dir, velocity, out point, out itemId)
                : _melee.AuthorityMeleeSeen(slot, eye, dir, velocity, target != null ? target.GetComponent<PlayerVitals>() : null, heightOnBody,
                    out point, out itemId);
            MeleeFeedbackRpc(itemId ?? string.Empty, hit, point);
            MeleeSwingRpc();
        }

        [ServerRpc]
        private void ShootRpc(int slot, Vector3 eye, Vector3 dir, float charge, float lagSec, int ghostId)
        {
            float now = Time.time;
            Arrow arrow = null;
            if (InReach(eye, Net_.maxActionReachM) && now >= _bowReadyAt - Net_.cooldownToleranceSec)
            {
                _bowReadyAt = Mathf.Max(_bowReadyAt, now - Net_.cooldownToleranceSec) + _balance.weapons.bow.cooldownSec;
                arrow = _bow.AuthorityShoot(slot, eye, dir, charge, SeenLag(lagSec));
                if (arrow != null) ShotObserversRpc(charge);
            }
            AnswerLaunch(ghostId, arrow);
            SendInventory(-1);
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
        public void SendInventoryToOwner(int filledSlot = -1)
        {
            if (IsServerInitialized && !IsOwner) SendInventory(filledSlot);
        }

        /// <summary>Host: the owner of this player hears its purchase.</summary>
        public void AnnouncePurchase()
        {
            if (IsServerInitialized && !IsOwner) PurchasedRpc(Owner);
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

        [TargetRpc]
        private void PurchasedRpc(NetworkConnection conn)
        {
            if (_shopper != null) _shopper.PlayPurchase();
        }

        [ObserversRpc]
        private void MeleeFeedbackRpc(string itemId, bool hit, Vector3 point)
        {
            if (IsOwner && !IsServerInitialized) return; // already shown when it struck
            _melee.PlayFeedback(string.IsNullOrEmpty(itemId) ? null : itemId, hit, point, IsOwner);
        }

        // The owner already raised its weapon and shot locally (instant feedback); the others see it here.
        [ObserversRpc]
        private void WindupObserversRpc(float windupSec)
        {
            if (!IsOwner && _heldView != null) _heldView.PlayWindup(windupSec);
        }

        [ObserversRpc]
        private void ShotObserversRpc(float charge)
        {
            if (!IsOwner) _bow.PlayShotFeedback(charge, false);
        }

        /// <summary>Host: the others see this player throw, place or use something.</summary>
        public void AnnounceGesture()
        {
            if (IsServerInitialized) MeleeSwingRpc();
        }

        [ObserversRpc(ExcludeOwner = true)]
        private void MeleeSwingRpc() { if (_heldView != null) _heldView.PlaySwing(); }
    }
}
