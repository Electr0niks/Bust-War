using System;
using UnityEngine;

namespace BustWars.Game.Inventory
{
    /// <summary>Links item ids (Core.Inventory.ItemIds) to their world prefab and hotbar icon color.</summary>
    [CreateAssetMenu(menuName = "Bust Wars/Item Catalog", fileName = "ItemCatalog")]
    public sealed class ItemCatalog : ScriptableObject
    {
        [Serializable]
        public struct Entry
        {
            public string itemId;
            public WorldItem prefab;
            public Color iconColor;
            public Building.Structure structure; // the piece it places (M4), null for other items
        }

        [SerializeField] private Entry[] entries = Array.Empty<Entry>();

        public bool TryGet(string itemId, out Entry entry)
        {
            foreach (Entry e in entries)
            {
                if (e.itemId == itemId)
                {
                    entry = e;
                    return true;
                }
            }
            entry = default;
            return false;
        }

        public void SetEntries(Entry[] value) => entries = value;
    }
}
