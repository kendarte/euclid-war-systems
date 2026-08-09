using EuclidWar.Systems.Inventory;
using UnityEngine;

namespace EuclidWar.Systems.Weapons
{
    public enum WeaponFireMode
    {
        SemiAutomatic,
        Automatic
    }

    public enum WeaponDelivery
    {
        Hitscan,
        Projectile
    }

    [CreateAssetMenu(fileName = "Weapon", menuName = "Euclid War/Weapons/Weapon")]
    public class WeaponDefinition : ItemDefinition
    {
        [Header("Weapon Identity")]
        [SerializeField] private WeaponFireMode fireMode = WeaponFireMode.SemiAutomatic;
        [SerializeField] private WeaponDelivery delivery = WeaponDelivery.Hitscan;
        [SerializeField] private GameObject equippedPrefab;

        [Header("Damage")]
        [SerializeField, Min(0f)] private float damage = 20f;
        [SerializeField, Min(0.1f)] private float range = 50f;
        [SerializeField, Min(1)] private int pellets = 1;
        [SerializeField, Range(0f, 25f)] private float spreadDegrees;
        [SerializeField] private LayerMask hitMask = ~0;
        [SerializeField] private QueryTriggerInteraction triggerInteraction = QueryTriggerInteraction.Ignore;

        [Header("Timing")]
        [SerializeField, Min(1f)] private float roundsPerMinute = 300f;
        [SerializeField, Min(0f)] private float reloadDuration = 1.5f;

        [Header("Ammunition")]
        [SerializeField] private ItemDefinition ammunitionItem;
        [SerializeField, Min(1)] private int magazineCapacity = 8;
        [SerializeField, Min(0)] private int startingLoadedAmmo = 8;

        [Header("Projectile")]
        [SerializeField] private WeaponProjectile projectilePrefab;
        [SerializeField, Min(0.1f)] private float projectileSpeed = 30f;
        [SerializeField, Min(0.1f)] private float projectileLifetime = 5f;

        [Header("Presentation")]
        [SerializeField] private GameObject muzzleFlashPrefab;
        [SerializeField, Min(0.01f)] private float muzzleFlashLifetime = 0.1f;
        [SerializeField] private AudioClip fireSound;
        [SerializeField] private AudioClip reloadSound;

        public override ItemCategory Category { get { return ItemCategory.Weapon; } }
        public override int InitialLoadedAmmo { get { return Mathf.Clamp(startingLoadedAmmo, 0, MagazineCapacity); } }
        public WeaponFireMode FireMode { get { return fireMode; } }
        public WeaponDelivery Delivery { get { return delivery; } }
        public GameObject EquippedPrefab { get { return equippedPrefab; } }
        public float Damage { get { return Mathf.Max(0f, damage); } }
        public float Range { get { return Mathf.Max(0.1f, range); } }
        public int Pellets { get { return Mathf.Max(1, pellets); } }
        public float SpreadDegrees { get { return Mathf.Max(0f, spreadDegrees); } }
        public LayerMask HitMask { get { return hitMask; } }
        public QueryTriggerInteraction TriggerInteraction { get { return triggerInteraction; } }
        public float SecondsBetweenShots { get { return 60f / Mathf.Max(1f, roundsPerMinute); } }
        public float ReloadDuration { get { return Mathf.Max(0f, reloadDuration); } }
        public ItemDefinition AmmunitionItem { get { return ammunitionItem; } }
        public int MagazineCapacity { get { return Mathf.Max(1, magazineCapacity); } }
        public WeaponProjectile ProjectilePrefab { get { return projectilePrefab; } }
        public float ProjectileSpeed { get { return Mathf.Max(0.1f, projectileSpeed); } }
        public float ProjectileLifetime { get { return Mathf.Max(0.1f, projectileLifetime); } }
        public GameObject MuzzleFlashPrefab { get { return muzzleFlashPrefab; } }
        public float MuzzleFlashLifetime { get { return Mathf.Max(0.01f, muzzleFlashLifetime); } }
        public AudioClip FireSound { get { return fireSound; } }
        public AudioClip ReloadSound { get { return reloadSound; } }

        public override string GetRuntimeDescription(InventoryEntry entry)
        {
            if (entry == null) return base.GetRuntimeDescription(entry);
            return base.GetRuntimeDescription(entry) + "\n\nLoaded: " + Mathf.Max(0, entry.LoadedAmmo) + " / " + MagazineCapacity;
        }

        protected override void OnValidate()
        {
            base.OnValidate();
            magazineCapacity = Mathf.Max(1, magazineCapacity);
            startingLoadedAmmo = Mathf.Clamp(startingLoadedAmmo, 0, magazineCapacity);
            pellets = Mathf.Max(1, pellets);
        }
    }
}
