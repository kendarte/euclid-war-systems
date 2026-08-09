using System;
using System.Collections.Generic;
using UnityEngine;

namespace EuclidWar.Systems.Inventory
{
    public class InventoryManager : MonoBehaviour
    {
        [Header("Capacity")]
        [SerializeField, Min(1)] private int capacity = 8;
        [SerializeField] private List<InventoryEntry> slots = new List<InventoryEntry>();

        [Header("Combinations")]
        [SerializeField] private List<ItemCombinationRecipe> recipes = new List<ItemCombinationRecipe>();

        [Header("Events")]
        [SerializeField] private InventoryChangedEvent onInventoryChanged = new InventoryChangedEvent();
        [SerializeField] private InventorySlotEvent onItemUsed = new InventorySlotEvent();
        [SerializeField] private InventorySlotEvent onItemEquipped = new InventorySlotEvent();
        [SerializeField] private InventorySlotEvent onItemDiscarded = new InventorySlotEvent();

        [SerializeField, HideInInspector] private int equippedSlot = -1;

        public int Capacity { get { return capacity; } }
        public int EquippedSlotIndex { get { return equippedSlot; } }
        public IReadOnlyList<InventoryEntry> Slots { get { return slots; } }
        public InventoryChangedEvent OnInventoryChanged { get { return onInventoryChanged; } }
        public InventorySlotEvent OnItemUsed { get { return onItemUsed; } }
        public InventorySlotEvent OnItemEquipped { get { return onItemEquipped; } }
        public InventorySlotEvent OnItemDiscarded { get { return onItemDiscarded; } }

        private void Awake()
        {
            NormalizeSlots();
        }

        private void OnValidate()
        {
            capacity = Mathf.Max(1, capacity);
            NormalizeSlots();
        }

        public InventoryEntry GetSlot(int index)
        {
            if (index < 0 || index >= slots.Count) return null;
            return slots[index];
        }

        public bool TryAddItem(ItemDefinition item, int amount, out int remainder)
        {
            remainder = Mathf.Max(0, amount);
            if (item == null || remainder == 0) return false;

            NormalizeSlots();
            int originalAmount = remainder;

            if (item.MaxStack > 1)
            {
                for (int i = 0; i < slots.Count && remainder > 0; i++)
                {
                    if (slots[i].CanStack(item)) remainder = slots[i].Add(remainder);
                }
            }

            for (int i = 0; i < slots.Count && remainder > 0; i++)
            {
                if (!slots[i].IsEmpty) continue;

                int accepted = Mathf.Min(remainder, item.MaxStack);
                slots[i] = new InventoryEntry(item, accepted, item.InitialLoadedAmmo);
                remainder -= accepted;
            }

            bool changed = remainder < originalAmount;
            if (changed) NotifyChanged();
            return remainder == 0;
        }

        public bool TryAddItem(ItemDefinition item, int amount)
        {
            int remainder;
            return TryAddItem(item, amount, out remainder);
        }

        public int CountItem(ItemDefinition item)
        {
            if (item == null) return 0;
            int total = 0;
            for (int i = 0; i < slots.Count; i++)
            {
                if (!slots[i].IsEmpty && slots[i].Item == item) total += slots[i].Quantity;
            }
            return total;
        }

        public bool HasItem(ItemDefinition item, int amount = 1)
        {
            return CountItem(item) >= Mathf.Max(1, amount);
        }

        public bool TryRemoveItem(ItemDefinition item, int amount)
        {
            amount = Mathf.Max(0, amount);
            if (item == null || amount == 0 || CountItem(item) < amount) return false;

            int remaining = amount;
            for (int i = slots.Count - 1; i >= 0 && remaining > 0; i--)
            {
                if (slots[i].IsEmpty || slots[i].Item != item) continue;
                remaining -= slots[i].Remove(remaining);
                if (slots[i].IsEmpty && equippedSlot == i) equippedSlot = -1;
            }

            NotifyChanged();
            return true;
        }

        public bool TryUseSlot(int index, GameObject user)
        {
            InventoryEntry entry = GetSlot(index);
            if (entry == null || entry.IsEmpty || !entry.Item.TryUse(user)) return false;

            ItemDefinition usedItem = entry.Item;
            if (usedItem.ConsumeOnUse)
            {
                entry.Remove(1);
                if (entry.IsEmpty && equippedSlot == index) equippedSlot = -1;
            }

            onItemUsed.Invoke(index, usedItem);
            NotifyChanged();
            return true;
        }

        public bool TryEquipSlot(int index)
        {
            InventoryEntry entry = GetSlot(index);
            if (entry == null || entry.IsEmpty || entry.Item.Category != ItemCategory.Weapon) return false;

            equippedSlot = index;
            onItemEquipped.Invoke(index, entry.Item);
            NotifyChanged();
            return true;
        }

        public bool TryDiscardSlot(int index, int amount = 1)
        {
            InventoryEntry entry = GetSlot(index);
            if (entry == null || entry.IsEmpty || !entry.Item.CanDiscard) return false;

            ItemDefinition discarded = entry.Item;
            entry.Remove(Mathf.Max(1, amount));
            if (entry.IsEmpty && equippedSlot == index) equippedSlot = -1;

            onItemDiscarded.Invoke(index, discarded);
            NotifyChanged();
            return true;
        }

        public bool TryCombineSlots(int firstIndex, int secondIndex)
        {
            if (firstIndex == secondIndex) return false;
            InventoryEntry first = GetSlot(firstIndex);
            InventoryEntry second = GetSlot(secondIndex);
            if (first == null || second == null || first.IsEmpty || second.IsEmpty) return false;

            ItemCombinationRecipe recipe = null;
            int consumeFirst = 0;
            int consumeSecond = 0;
            for (int i = 0; i < recipes.Count; i++)
            {
                if (recipes[i] != null && recipes[i].TryMatch(first, second, out consumeFirst, out consumeSecond))
                {
                    recipe = recipes[i];
                    break;
                }
            }

            if (recipe == null) return false;

            List<InventoryEntry> backup = CloneSlots();
            int previousEquippedSlot = equippedSlot;

            first.Remove(consumeFirst);
            second.Remove(consumeSecond);
            if (first.IsEmpty && equippedSlot == firstIndex) equippedSlot = -1;
            if (second.IsEmpty && equippedSlot == secondIndex) equippedSlot = -1;

            int remainder;
            TryAddItemInternal(recipe.ResultItem, recipe.ResultQuantity, out remainder);
            if (remainder > 0)
            {
                slots = backup;
                equippedSlot = previousEquippedSlot;
                return false;
            }

            NotifyChanged();
            return true;
        }

        public void SetLoadedAmmo(int slotIndex, int amount)
        {
            InventoryEntry entry = GetSlot(slotIndex);
            if (entry == null || entry.IsEmpty) return;
            entry.SetLoadedAmmo(amount);
            NotifyChanged();
        }

        public void NotifySlotChanged()
        {
            NotifyChanged();
        }

        public string CaptureStateJson(bool prettyPrint = false)
        {
            InventorySaveData data = new InventorySaveData();
            data.equippedSlot = equippedSlot;
            for (int i = 0; i < slots.Count; i++)
            {
                InventoryEntry entry = slots[i];
                InventorySaveSlot saveSlot = new InventorySaveSlot();
                if (entry != null && !entry.IsEmpty)
                {
                    saveSlot.itemId = entry.Item.ItemId;
                    saveSlot.quantity = entry.Quantity;
                    saveSlot.loadedAmmo = entry.LoadedAmmo;
                }
                data.slots.Add(saveSlot);
            }
            return JsonUtility.ToJson(data, prettyPrint);
        }

        public bool RestoreStateJson(string json, ItemDatabase database)
        {
            if (string.IsNullOrEmpty(json) || database == null) return false;

            InventorySaveData data;
            try
            {
                data = JsonUtility.FromJson<InventorySaveData>(json);
            }
            catch (Exception)
            {
                return false;
            }

            if (data == null || data.slots == null) return false;

            slots = new List<InventoryEntry>();
            for (int i = 0; i < capacity; i++)
            {
                if (i < data.slots.Count && !string.IsNullOrEmpty(data.slots[i].itemId))
                {
                    ItemDefinition item = database.Find(data.slots[i].itemId);
                    if (item != null)
                    {
                        slots.Add(new InventoryEntry(item, data.slots[i].quantity, data.slots[i].loadedAmmo));
                        continue;
                    }
                }
                slots.Add(new InventoryEntry());
            }

            equippedSlot = data.equippedSlot >= 0 && data.equippedSlot < slots.Count &&
                           !slots[data.equippedSlot].IsEmpty &&
                           slots[data.equippedSlot].Item.Category == ItemCategory.Weapon
                ? data.equippedSlot
                : -1;

            NotifyChanged();
            return true;
        }

        private bool TryAddItemInternal(ItemDefinition item, int amount, out int remainder)
        {
            remainder = Mathf.Max(0, amount);
            if (item == null || remainder == 0) return false;

            if (item.MaxStack > 1)
            {
                for (int i = 0; i < slots.Count && remainder > 0; i++)
                {
                    if (slots[i].CanStack(item)) remainder = slots[i].Add(remainder);
                }
            }

            for (int i = 0; i < slots.Count && remainder > 0; i++)
            {
                if (!slots[i].IsEmpty) continue;
                int accepted = Mathf.Min(remainder, item.MaxStack);
                slots[i] = new InventoryEntry(item, accepted, item.InitialLoadedAmmo);
                remainder -= accepted;
            }

            return remainder == 0;
        }

        private void NormalizeSlots()
        {
            if (slots == null) slots = new List<InventoryEntry>();
            while (slots.Count < capacity) slots.Add(new InventoryEntry());
            while (slots.Count > capacity) slots.RemoveAt(slots.Count - 1);
            for (int i = 0; i < slots.Count; i++)
            {
                if (slots[i] == null) slots[i] = new InventoryEntry();
            }
            if (equippedSlot >= slots.Count) equippedSlot = -1;
        }

        private List<InventoryEntry> CloneSlots()
        {
            List<InventoryEntry> copy = new List<InventoryEntry>(slots.Count);
            for (int i = 0; i < slots.Count; i++) copy.Add(slots[i].Clone());
            return copy;
        }

        private void NotifyChanged()
        {
            onInventoryChanged.Invoke();
        }
    }

    [Serializable]
    public class InventorySaveData
    {
        public int equippedSlot = -1;
        public List<InventorySaveSlot> slots = new List<InventorySaveSlot>();
    }

    [Serializable]
    public class InventorySaveSlot
    {
        public string itemId;
        public int quantity;
        public int loadedAmmo = -1;
    }
}
