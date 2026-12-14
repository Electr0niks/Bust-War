using System;
using BustWars.Game.Inventory;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace BustWars.Game.Network
{
    /// <summary>
    /// The player this machine controls. In multiplayer every player prefab is in the scene, so the HUD
    /// binds to this one when it appears instead of holding a reference set in the editor.
    /// </summary>
    [NoAutoStaticsCleanup] // Reset by ResetStatics below.
    public static class LocalPlayer
    {
        public static GameObject Root { get; private set; }
        public static PlayerInventoryHolder Holder { get; private set; }
        public static ItemThrower Thrower { get; private set; }

        /// <summary>Raised once the local player exists (or immediately for late subscribers via Bind).</summary>
        public static event Action Changed;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Root = null;
            Holder = null;
            Thrower = null;
            Changed = null;
        }

        public static void Set(GameObject root)
        {
            Root = root;
            Holder = root != null ? root.GetComponent<PlayerInventoryHolder>() : null;
            Thrower = root != null ? root.GetComponent<ItemThrower>() : null;
            Changed?.Invoke();
        }

        public static void Clear(GameObject root)
        {
            if (Root == root) Set(null);
        }
    }
}
