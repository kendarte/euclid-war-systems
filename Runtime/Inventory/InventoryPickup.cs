using UnityEngine;

namespace EuclidWar.Systems.Inventory
{
    [RequireComponent(typeof(Collider))]
    public class InventoryPickup : MonoBehaviour
    {
        [SerializeField] private ItemDefinition item;
        [SerializeField, Min(1)] private int quantity = 1;
        [SerializeField] private bool destroyWhenCollected = true;

        public bool TryCollect(InventoryManager inventory)
        {
            if (inventory == null || item == null) return false;

            int remainder;
            inventory.TryAddItem(item, quantity, out remainder);
            int collected = quantity - remainder;
            if (collected <= 0) return false;

            quantity = remainder;
            if (quantity <= 0 && destroyWhenCollected) Destroy(gameObject);
            return true;
        }
    }
}
