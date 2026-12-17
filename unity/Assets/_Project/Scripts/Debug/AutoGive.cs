#if UNITY_EDITOR || DEBUG
using System;
using BustWars.Game.Inventory;
using BustWars.Game.Network;
using BustWars.Game.Player;
using UnityEngine;

namespace BustWars.Game.DebugTools
{
    /// <summary>
    /// Test only: "-bwautogive bow+arrow+crate" makes the host keep those objects in the hands of the players on
    /// other machines (automated network tests).
    /// </summary>
    public sealed class AutoGive : MonoBehaviour
    {
        private string[] _items;
        private float _next;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Boot()
        {
            string[] args = Environment.GetCommandLineArgs();
            int at = Array.IndexOf(args, "-bwautogive");
            if (at < 0 || at + 1 >= args.Length) return;
            var give = new GameObject("AutoGive").AddComponent<AutoGive>();
            DontDestroyOnLoad(give.gameObject);
            give._items = args[at + 1].Split('+');
        }

        private void Update()
        {
            if (!Net.IsOnline || !Net.HasAuthority || Time.time < _next) return;
            _next = Time.time + 1f;
            for (int i = WorldItem.Active.Count - 1; i >= 0; i--) // keeps the range clear
                if (WorldItem.Active[i].Thrower != null && WorldItem.Active[i].Body.linearVelocity.magnitude < 1f) Net.Despawn(WorldItem.Active[i].gameObject);
            foreach (PlayerMotor m in PlayerMotor.All)
            {
                if (m.gameObject == LocalPlayer.Root || !m.TryGetComponent(out PlayerInventoryHolder holder) || holder.Inventory == null) continue;
                foreach (string id in _items)
                    if (holder.Inventory.CountOf(id) == 0) holder.Inventory.Add(id, id == Core.Inventory.ItemIds.Bow ? 1 : 5);
                m.GetComponent<PlayerActions>().SendInventoryToOwner();
            }
        }
    }
}
#endif
