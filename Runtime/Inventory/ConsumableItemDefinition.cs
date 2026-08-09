using UnityEngine;

namespace EuclidWar.Systems.Inventory
{
    [CreateAssetMenu(fileName = "Consumable", menuName = "Euclid War/Inventory/Consumable")]
    public class ConsumableItemDefinition : ItemDefinition
    {
        [SerializeField] private string effectId = "restore.health";
        [SerializeField] private float value = 25f;

        public string EffectId { get { return effectId; } }
        public float Value { get { return value; } }
        public override ItemCategory Category { get { return ItemCategory.Consumable; } }

        public override bool TryUse(GameObject user)
        {
            if (user == null) return false;

            MonoBehaviour[] behaviours = user.GetComponentsInParent<MonoBehaviour>(true);
            for (int i = 0; i < behaviours.Length; i++)
            {
                IInventoryItemReceiver receiver = behaviours[i] as IInventoryItemReceiver;
                if (receiver != null && receiver.TryUseItem(this, value, effectId))
                {
                    return true;
                }
            }

            behaviours = user.GetComponentsInChildren<MonoBehaviour>(true);
            for (int i = 0; i < behaviours.Length; i++)
            {
                IInventoryItemReceiver receiver = behaviours[i] as IInventoryItemReceiver;
                if (receiver != null && receiver.TryUseItem(this, value, effectId))
                {
                    return true;
                }
            }

            return false;
        }
    }
}
