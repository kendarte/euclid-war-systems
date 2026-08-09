using UnityEngine;

namespace EuclidWar.Systems.Inventory
{
    [CreateAssetMenu(fileName = "Item", menuName = "Euclid War/Inventory/Item")]
    public class ItemDefinition : ScriptableObject
    {
        [Header("Identity")]
        [SerializeField] private string itemId = "item.id";
        [SerializeField] private string displayName = "Item";
        [SerializeField, TextArea(2, 6)] private string description;
        [SerializeField] private ItemCategory category = ItemCategory.Material;

        [Header("Presentation")]
        [SerializeField] private Sprite icon;
        [SerializeField] private GameObject examinePrefab;

        [Header("Inventory Rules")]
        [SerializeField, Min(1)] private int maxStack = 1;
        [SerializeField] private bool canDiscard = true;
        [SerializeField] private bool consumeOnUse;

        public string ItemId { get { return itemId; } }
        public string DisplayName { get { return displayName; } }
        public string Description { get { return description; } }
        public virtual ItemCategory Category { get { return category; } }
        public Sprite Icon { get { return icon; } }
        public GameObject ExaminePrefab { get { return examinePrefab; } }
        public int MaxStack { get { return Mathf.Max(1, maxStack); } }
        public bool CanDiscard { get { return canDiscard; } }
        public bool ConsumeOnUse { get { return consumeOnUse; } }
        public virtual int InitialLoadedAmmo { get { return -1; } }

        public virtual bool TryUse(GameObject user)
        {
            return false;
        }

        public virtual string GetRuntimeDescription(InventoryEntry entry)
        {
            return description;
        }

        protected virtual void OnValidate()
        {
            maxStack = Mathf.Max(1, maxStack);
            if (category == ItemCategory.KeyItem) canDiscard = false;
        }
    }
}
