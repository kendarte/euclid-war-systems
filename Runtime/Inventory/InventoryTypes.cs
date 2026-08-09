using System;
using UnityEngine;
using UnityEngine.Events;

namespace EuclidWar.Systems.Inventory
{
    public enum ItemCategory
    {
        Consumable,
        Weapon,
        Ammunition,
        KeyItem,
        Material
    }

    public enum InventoryAction
    {
        Use,
        Equip,
        Examine,
        Combine,
        Discard
    }

    [Serializable]
    public class InventoryChangedEvent : UnityEvent { }

    [Serializable]
    public class InventoryItemEvent : UnityEvent<ItemDefinition> { }

    [Serializable]
    public class InventorySlotEvent : UnityEvent<int, ItemDefinition> { }

    public interface IInventoryItemReceiver
    {
        bool TryUseItem(ItemDefinition item, float value, string effectId);
    }
}
