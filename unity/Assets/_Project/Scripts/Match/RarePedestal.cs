using System;
using BustWars.Core.Config;
using BustWars.Core.Match;
using BustWars.Game.Audio;
using BustWars.Game.Config;
using BustWars.Game.Inventory;
using BustWars.Game.Network;
using UnityEngine;

namespace BustWars.Game.Match
{
    /// <summary>
    /// M3 step 4: the center pedestal (GDD section 7). Where the rules run, a random rare item appears on it
    /// every economy.rareSpawnSec; the countdown only runs while the pedestal is empty, so items never pile up.
    /// Each appearance is announced to everyone.
    /// </summary>
    public sealed class RarePedestal : MonoBehaviour
    {
        [SerializeField] private ItemCatalog catalog;
        [SerializeField] private float topOffsetM = 0.9f;
        [SerializeField] private float freeDistanceM = 1.5f;

        private BalanceConfig _balance;
        private RareItemSpawner _spawner;
        private WorldItem _current;
        private NetworkRarePedestal _net;

        /// <summary>A rare item appeared (item id), raised on every machine.</summary>
        public event Action<string> Spawned;

        private Vector3 Top => transform.position + Vector3.up * topOffsetM;

        private void Awake()
        {
            _balance = BalanceLoader.Current;
            if (_balance == null || catalog == null) { enabled = false; return; }
            _spawner = new RareItemSpawner(_balance, new System.Random());
            _net = GetComponent<NetworkRarePedestal>();
        }

        // Free once the last item was taken, knocked off or destroyed.
        private bool IsFree =>
            _current == null || !_current.isActiveAndEnabled || (_current.transform.position - Top).sqrMagnitude > freeDistanceM * freeDistanceM;

        private void Update()
        {
            if (!Net.HasAuthority) return;
            // Phases: nothing during the preparation, every 60 s from the tension on (GDD section 7).
            MatchDirector director = MatchDirector.Current;
            if (director != null && (director.Clock.IsPreparation || director.Clock.IsOver)) return;
            float interval = director != null ? director.Clock.RareSpawnIntervalSec : _balance.economy.rareSpawnSec;
            string id = _spawner.Tick(Time.deltaTime, interval, IsFree);
            if (id != null) SpawnNow(id);
        }

        /// <summary>Rules, rematch: the countdown starts over (the item on the pedestal is cleared with the others).</summary>
        public void AuthorityReset()
        {
            _spawner = new RareItemSpawner(_balance, new System.Random());
            _current = null;
        }

        /// <summary>Rules: puts this item on the pedestal now (also the F8 debug key).</summary>
        public void SpawnNow(string itemId)
        {
            if (!Net.HasAuthority || !catalog.TryGet(itemId, out ItemCatalog.Entry entry) || entry.prefab == null) return;
            _current = Net.Spawn(entry.prefab, Top, Quaternion.identity);
            if (_current == null) return;
            _current.Count = 1;
            if (_net != null && _net.IsSpawned) _net.AnnounceSpawn(itemId);
            else PlaySpawned(itemId);
        }

        /// <summary>Every machine: the jingle and the message.</summary>
        public void PlaySpawned(string itemId)
        {
            SfxPlayer.PlayAt(Sfx.Jingle, Top, 1f);
            SfxPlayer.Play2D(Sfx.Jingle, 0.35f); // heard from anywhere on the map, louder near the center
            Spawned?.Invoke(itemId);
        }
    }
}
