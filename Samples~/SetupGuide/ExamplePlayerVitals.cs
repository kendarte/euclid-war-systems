using EuclidWar.Systems.Inventory;
using EuclidWar.Systems.Weapons;
using UnityEngine;

namespace EuclidWar.Systems.Samples
{
    public class ExamplePlayerVitals : MonoBehaviour, IInventoryItemReceiver, IWeaponDamageReceiver
    {
        [SerializeField, Min(1f)] private float maximumHealth = 100f;
        [SerializeField] private float currentHealth = 100f;

        public float CurrentHealth { get { return currentHealth; } }
        public float MaximumHealth { get { return maximumHealth; } }

        private void Awake()
        {
            currentHealth = Mathf.Clamp(currentHealth, 0f, maximumHealth);
        }

        public bool TryUseItem(ItemDefinition item, float value, string effectId)
        {
            if (effectId != "restore.health" || currentHealth >= maximumHealth) return false;
            currentHealth = Mathf.Min(maximumHealth, currentHealth + Mathf.Max(0f, value));
            return true;
        }

        public void ReceiveWeaponDamage(WeaponDamageInfo damageInfo)
        {
            currentHealth = Mathf.Max(0f, currentHealth - Mathf.Max(0f, damageInfo.damage));
        }
    }
}
