using EuclidWar.Systems.Weapons;
using UnityEngine;
using UnityEngine.UI;

namespace EuclidWar.Systems.UI
{
    public class WeaponAmmoHUD : MonoBehaviour
    {
        [SerializeField] private WeaponController weaponController;
        [SerializeField] private Text weaponNameText;
        [SerializeField] private Text ammunitionText;

        private void Awake()
        {
            if (weaponController == null) weaponController = GetComponentInParent<WeaponController>();
        }

        private void OnEnable()
        {
            if (weaponController == null) return;
            weaponController.OnWeaponEquipped.AddListener(HandleEquipped);
            weaponController.OnAmmoChanged.AddListener(HandleAmmo);
            HandleEquipped(weaponController.EquippedWeapon);
        }

        private void OnDisable()
        {
            if (weaponController == null) return;
            weaponController.OnWeaponEquipped.RemoveListener(HandleEquipped);
            weaponController.OnAmmoChanged.RemoveListener(HandleAmmo);
        }

        private void HandleEquipped(WeaponDefinition weapon)
        {
            if (weaponNameText != null) weaponNameText.text = weapon != null ? weapon.DisplayName : string.Empty;
            if (weapon == null && ammunitionText != null) ammunitionText.text = string.Empty;
        }

        private void HandleAmmo(int loaded, int reserve)
        {
            if (ammunitionText != null) ammunitionText.text = loaded + " / " + reserve;
        }
    }
}
