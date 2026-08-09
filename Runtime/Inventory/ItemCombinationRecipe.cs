using UnityEngine;

namespace EuclidWar.Systems.Inventory
{
    [CreateAssetMenu(fileName = "Combination Recipe", menuName = "Euclid War/Inventory/Combination Recipe")]
    public class ItemCombinationRecipe : ScriptableObject
    {
        [SerializeField] private ItemDefinition firstItem;
        [SerializeField, Min(1)] private int firstQuantity = 1;
        [SerializeField] private ItemDefinition secondItem;
        [SerializeField, Min(1)] private int secondQuantity = 1;
        [SerializeField] private bool orderIndependent = true;
        [SerializeField] private ItemDefinition resultItem;
        [SerializeField, Min(1)] private int resultQuantity = 1;

        public ItemDefinition ResultItem { get { return resultItem; } }
        public int ResultQuantity { get { return Mathf.Max(1, resultQuantity); } }

        public bool TryMatch(InventoryEntry first, InventoryEntry second, out int consumeFirst, out int consumeSecond)
        {
            consumeFirst = 0;
            consumeSecond = 0;
            if (first == null || second == null || first.IsEmpty || second.IsEmpty || resultItem == null) return false;

            if (first.Item == firstItem && second.Item == secondItem &&
                first.Quantity >= firstQuantity && second.Quantity >= secondQuantity)
            {
                consumeFirst = firstQuantity;
                consumeSecond = secondQuantity;
                return true;
            }

            if (orderIndependent && first.Item == secondItem && second.Item == firstItem &&
                first.Quantity >= secondQuantity && second.Quantity >= firstQuantity)
            {
                consumeFirst = secondQuantity;
                consumeSecond = firstQuantity;
                return true;
            }

            return false;
        }
    }
}
