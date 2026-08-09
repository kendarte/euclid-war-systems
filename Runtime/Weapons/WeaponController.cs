using System.Collections;
using EuclidWar.Systems.Inventory;
using UnityEngine;

namespace EuclidWar.Systems.Weapons
{
    public class WeaponController : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private InventoryManager inventory;
        [SerializeField] private Camera aimCamera;
        [SerializeField] private Transform muzzle;
        [SerializeField] private Transform weaponVisualRoot;
        [SerializeField] private AudioSource audioSource;

        [Header("Behavior")]
        [SerializeField] private bool autoReloadWhenEmpty;

        [Header("Events")]
        [SerializeField] private WeaponDefinitionEvent onWeaponEquipped = new WeaponDefinitionEvent();
        [SerializeField] private WeaponDefinitionEvent onWeaponFired = new WeaponDefinitionEvent();
        [SerializeField] private WeaponDefinitionEvent onReloadStarted = new WeaponDefinitionEvent();
        [SerializeField] private WeaponDefinitionEvent onReloadCompleted = new WeaponDefinitionEvent();
        [SerializeField] private WeaponDefinitionEvent onEmpty = new WeaponDefinitionEvent();
        [SerializeField] private WeaponAmmoEvent onAmmoChanged = new WeaponAmmoEvent();
        [SerializeField] private WeaponHitEvent onHit = new WeaponHitEvent();

        private WeaponDefinition equippedWeapon;
        private int equippedSlot = -1;
        private float nextFireTime;
        private Coroutine reloadRoutine;
        private GameObject activeWeaponVisual;

        public WeaponDefinition EquippedWeapon { get { return equippedWeapon; } }
        public int EquippedSlotIndex { get { return equippedSlot; } }
        public bool IsReloading { get { return reloadRoutine != null; } }
        public WeaponDefinitionEvent OnWeaponEquipped { get { return onWeaponEquipped; } }
        public WeaponDefinitionEvent OnWeaponFired { get { return onWeaponFired; } }
        public WeaponAmmoEvent OnAmmoChanged { get { return onAmmoChanged; } }

        private void Awake()
        {
            if (inventory == null) inventory = GetComponentInParent<InventoryManager>();
            if (aimCamera == null) aimCamera = GetComponentInChildren<Camera>();
            if (aimCamera == null) aimCamera = Camera.main;
            if (muzzle == null) muzzle = transform;
            if (audioSource == null) audioSource = GetComponent<AudioSource>();
        }

        private void OnEnable()
        {
            if (inventory == null) return;
            inventory.OnItemEquipped.AddListener(HandleInventoryEquip);
            inventory.OnInventoryChanged.AddListener(HandleInventoryChanged);
        }

        private void Start()
        {
            if (inventory != null && inventory.EquippedSlotIndex >= 0)
            {
                EquipFromInventorySlot(inventory.EquippedSlotIndex);
            }
        }

        private void OnDisable()
        {
            if (inventory != null)
            {
                inventory.OnItemEquipped.RemoveListener(HandleInventoryEquip);
                inventory.OnInventoryChanged.RemoveListener(HandleInventoryChanged);
            }
            CancelReload();
        }

        public bool EquipFromInventorySlot(int slotIndex)
        {
            if (inventory == null) return false;
            InventoryEntry entry = inventory.GetSlot(slotIndex);
            WeaponDefinition weapon = entry != null ? entry.Item as WeaponDefinition : null;
            if (weapon == null) return false;

            CancelReload();
            equippedSlot = slotIndex;
            equippedWeapon = weapon;
            RebuildWeaponVisual();
            onWeaponEquipped.Invoke(equippedWeapon);
            NotifyAmmoChanged();
            return true;
        }

        public void Unequip()
        {
            CancelReload();
            equippedWeapon = null;
            equippedSlot = -1;
            if (activeWeaponVisual != null) Destroy(activeWeaponVisual);
            activeWeaponVisual = null;
            onWeaponEquipped.Invoke(null);
            onAmmoChanged.Invoke(0, 0);
        }

        public bool TryFire()
        {
            if (equippedWeapon == null || inventory == null || IsReloading || Time.time < nextFireTime) return false;

            InventoryEntry entry = inventory.GetSlot(equippedSlot);
            if (entry == null || entry.IsEmpty || entry.Item != equippedWeapon)
            {
                Unequip();
                return false;
            }

            if (!entry.TryConsumeLoadedRound())
            {
                onEmpty.Invoke(equippedWeapon);
                if (autoReloadWhenEmpty) TryReload();
                return false;
            }

            nextFireTime = Time.time + equippedWeapon.SecondsBetweenShots;
            inventory.NotifySlotChanged();

            PlayFirePresentation();

            for (int i = 0; i < equippedWeapon.Pellets; i++)
            {
                Vector3 origin = ResolveShotOrigin();
                Vector3 direction = ResolveShotDirection();
                if (equippedWeapon.Delivery == WeaponDelivery.Projectile)
                    SpawnProjectile(origin, direction);
                else
                    FireHitscan(origin, direction);
            }

            onWeaponFired.Invoke(equippedWeapon);
            NotifyAmmoChanged();
            return true;
        }

        public bool TryReload()
        {
            if (equippedWeapon == null || inventory == null || IsReloading) return false;

            InventoryEntry entry = inventory.GetSlot(equippedSlot);
            if (entry == null || entry.IsEmpty || entry.Item != equippedWeapon) return false;

            int needed = equippedWeapon.MagazineCapacity - Mathf.Max(0, entry.LoadedAmmo);
            ItemDefinition ammunition = equippedWeapon.AmmunitionItem;
            if (needed <= 0 || ammunition == null || inventory.CountItem(ammunition) <= 0) return false;

            reloadRoutine = StartCoroutine(ReloadRoutine(equippedSlot, equippedWeapon));
            return true;
        }

        public void CancelReload()
        {
            if (reloadRoutine == null) return;
            StopCoroutine(reloadRoutine);
            reloadRoutine = null;
        }

        private IEnumerator ReloadRoutine(int slotIndex, WeaponDefinition weapon)
        {
            onReloadStarted.Invoke(weapon);
            if (audioSource != null && weapon.ReloadSound != null) audioSource.PlayOneShot(weapon.ReloadSound);

            if (weapon.ReloadDuration > 0f) yield return new WaitForSeconds(weapon.ReloadDuration);

            if (equippedWeapon != weapon || equippedSlot != slotIndex || inventory == null)
            {
                reloadRoutine = null;
                yield break;
            }

            InventoryEntry entry = inventory.GetSlot(slotIndex);
            if (entry == null || entry.IsEmpty || entry.Item != weapon)
            {
                reloadRoutine = null;
                yield break;
            }

            int needed = weapon.MagazineCapacity - Mathf.Max(0, entry.LoadedAmmo);
            int available = inventory.CountItem(weapon.AmmunitionItem);
            int amount = Mathf.Min(needed, available);

            if (amount > 0 && inventory.TryRemoveItem(weapon.AmmunitionItem, amount))
            {
                entry = inventory.GetSlot(slotIndex);
                if (entry != null && !entry.IsEmpty && entry.Item == weapon)
                {
                    entry.SetLoadedAmmo(entry.LoadedAmmo + amount);
                    inventory.NotifySlotChanged();
                }
            }

            reloadRoutine = null;
            onReloadCompleted.Invoke(weapon);
            NotifyAmmoChanged();
        }

        private void FireHitscan(Vector3 origin, Vector3 direction)
        {
            RaycastHit hit;
            if (!Physics.Raycast(origin, direction, out hit, equippedWeapon.Range, equippedWeapon.HitMask, equippedWeapon.TriggerInteraction)) return;

            WeaponDamageInfo info = CreateDamageInfo(origin, direction, hit.point, hit.normal);
            DeliverDamage(hit.collider, info);
            onHit.Invoke(equippedWeapon, hit.point);
        }

        private void SpawnProjectile(Vector3 origin, Vector3 direction)
        {
            WeaponProjectile prefab = equippedWeapon.ProjectilePrefab;
            if (prefab == null) return;

            WeaponProjectile projectile = Instantiate(prefab, origin, Quaternion.LookRotation(direction));
            WeaponDamageInfo info = CreateDamageInfo(origin, direction, origin, -direction);
            projectile.Initialize(info, equippedWeapon.ProjectileSpeed, equippedWeapon.ProjectileLifetime, gameObject);
        }

        private WeaponDamageInfo CreateDamageInfo(Vector3 origin, Vector3 direction, Vector3 point, Vector3 normal)
        {
            WeaponDamageInfo info = new WeaponDamageInfo();
            info.weapon = equippedWeapon;
            info.source = gameObject;
            info.damage = equippedWeapon.Damage;
            info.origin = origin;
            info.point = point;
            info.normal = normal;
            info.direction = direction;
            return info;
        }

        internal static void DeliverDamage(Collider targetCollider, WeaponDamageInfo info)
        {
            if (targetCollider == null) return;

            MonoBehaviour[] behaviours = targetCollider.GetComponentsInParent<MonoBehaviour>(true);
            for (int i = 0; i < behaviours.Length; i++)
            {
                IWeaponDamageReceiver receiver = behaviours[i] as IWeaponDamageReceiver;
                if (receiver != null)
                {
                    receiver.ReceiveWeaponDamage(info);
                    return;
                }
            }
        }

        private Vector3 ResolveShotOrigin()
        {
            if (equippedWeapon.Delivery == WeaponDelivery.Projectile && muzzle != null) return muzzle.position;
            return aimCamera != null ? aimCamera.transform.position : muzzle.position;
        }

        private Vector3 ResolveShotDirection()
        {
            Vector3 forward = aimCamera != null ? aimCamera.transform.forward : muzzle.forward;
            if (equippedWeapon.SpreadDegrees <= 0f) return forward.normalized;

            Vector2 spread = Random.insideUnitCircle * equippedWeapon.SpreadDegrees;
            Quaternion rotation = Quaternion.AngleAxis(spread.x, aimCamera != null ? aimCamera.transform.up : transform.up) *
                                  Quaternion.AngleAxis(spread.y, aimCamera != null ? aimCamera.transform.right : transform.right);
            return (rotation * forward).normalized;
        }

        private void PlayFirePresentation()
        {
            if (audioSource != null && equippedWeapon.FireSound != null) audioSource.PlayOneShot(equippedWeapon.FireSound);
            if (equippedWeapon.MuzzleFlashPrefab != null && muzzle != null)
            {
                GameObject flash = Instantiate(equippedWeapon.MuzzleFlashPrefab, muzzle.position, muzzle.rotation, muzzle);
                Destroy(flash, equippedWeapon.MuzzleFlashLifetime);
            }
        }

        private void RebuildWeaponVisual()
        {
            if (activeWeaponVisual != null) Destroy(activeWeaponVisual);
            activeWeaponVisual = null;

            if (equippedWeapon == null || equippedWeapon.EquippedPrefab == null || weaponVisualRoot == null) return;
            activeWeaponVisual = Instantiate(equippedWeapon.EquippedPrefab, weaponVisualRoot);
            activeWeaponVisual.transform.localPosition = Vector3.zero;
            activeWeaponVisual.transform.localRotation = Quaternion.identity;
        }

        private void HandleInventoryEquip(int slotIndex, ItemDefinition item)
        {
            EquipFromInventorySlot(slotIndex);
        }

        private void HandleInventoryChanged()
        {
            if (equippedSlot < 0 || inventory == null) return;
            InventoryEntry entry = inventory.GetSlot(equippedSlot);
            if (entry == null || entry.IsEmpty || entry.Item != equippedWeapon)
            {
                Unequip();
                return;
            }
            NotifyAmmoChanged();
        }

        private void NotifyAmmoChanged()
        {
            if (inventory == null || equippedWeapon == null || equippedSlot < 0)
            {
                onAmmoChanged.Invoke(0, 0);
                return;
            }

            InventoryEntry entry = inventory.GetSlot(equippedSlot);
            int loaded = entry != null ? Mathf.Max(0, entry.LoadedAmmo) : 0;
            int reserve = inventory.CountItem(equippedWeapon.AmmunitionItem);
            onAmmoChanged.Invoke(loaded, reserve);
        }
    }
}
