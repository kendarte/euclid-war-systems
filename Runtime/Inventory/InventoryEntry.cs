using System;
using UnityEngine;

namespace EuclidWar.Systems.Inventory
{
    [Serializable]
    public class InventoryEntry
    {
        [SerializeField] private ItemDefinition item;
        [SerializeField, Min(0)] private int quantity;
        [SerializeField] private int loadedAmmo = -1;

        public ItemDefinition Item { get { return item; } }
        public int Quantity { get { return quantity; } }
        public int LoadedAmmo { get { return loadedAmmo; } }
        public bool IsEmpty { get { return item == null || quantity <= 0; } }

        public InventoryEntry() { }

        public InventoryEntry(ItemDefinition definition, int amount, int initialLoadedAmmo = -1)
        {
            item = definition;
            quantity = Mathf.Max(0, amount);
            loadedAmmo = initialLoadedAmmo;
        }

        public bool CanStack(ItemDefinition definition)
        {
            return !IsEmpty && item == definition && item.MaxStack > 1 && quantity < item.MaxStack;
        }

        public int Add(int amount)
        {
            if (item == null || amount <= 0) return amount;
            int accepted = Mathf.Min(amount, item.MaxStack - quantity);
            quantity += accepted;
            return amount - accepted;
        }

        public int Remove(int amount)
        {
            int removed = Mathf.Min(Mathf.Max(0, amount), quantity);
            quantity -= removed;
            if (quantity <= 0) Clear();
            return removed;
        }

        public void SetLoadedAmmo(int value)
        {
            loadedAmmo = Mathf.Max(0, value);
        }

        public bool TryConsumeLoadedRound()
        {
            if (loadedAmmo <= 0) return false;
            loadedAmmo--;
            return true;
        }

        public void Clear()
        {
            item = null;
            quantity = 0;
            loadedAmmo = -1;
        }

        public InventoryEntry Clone()
        {
            return new InventoryEntry(item, quantity, loadedAmmo);
        }
    }
}
