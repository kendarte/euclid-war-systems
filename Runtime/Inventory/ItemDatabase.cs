using System.Collections.Generic;
using UnityEngine;

namespace EuclidWar.Systems.Inventory
{
    [CreateAssetMenu(fileName = "Item Database", menuName = "Euclid War/Inventory/Item Database")]
    public class ItemDatabase : ScriptableObject
    {
        [SerializeField] private List<ItemDefinition> items = new List<ItemDefinition>();
        private Dictionary<string, ItemDefinition> lookup;

        public ItemDefinition Find(string itemId)
        {
            if (string.IsNullOrEmpty(itemId)) return null;
            BuildLookup();
            ItemDefinition item;
            lookup.TryGetValue(itemId, out item);
            return item;
        }

        private void BuildLookup()
        {
            if (lookup != null) return;
            lookup = new Dictionary<string, ItemDefinition>();
            for (int i = 0; i < items.Count; i++)
            {
                ItemDefinition item = items[i];
                if (item == null || string.IsNullOrEmpty(item.ItemId) || lookup.ContainsKey(item.ItemId)) continue;
                lookup.Add(item.ItemId, item);
            }
        }

        private void OnValidate()
        {
            lookup = null;
        }
    }
}
