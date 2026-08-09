using UnityEngine;

namespace EuclidWar.Systems.Weapons
{
    public class LegacyWeaponInput : MonoBehaviour
    {
        [SerializeField] private WeaponController weaponController;
        [SerializeField] private string fireButton = "Fire1";
        [SerializeField] private KeyCode reloadKey = KeyCode.R;

        private void Awake()
        {
            if (weaponController == null) weaponController = GetComponent<WeaponController>();
        }

        private void Update()
        {
            if (weaponController == null || weaponController.EquippedWeapon == null) return;

            bool fire = weaponController.EquippedWeapon.FireMode == WeaponFireMode.Automatic
                ? Input.GetButton(fireButton)
                : Input.GetButtonDown(fireButton);

            if (fire) weaponController.TryFire();
            if (Input.GetKeyDown(reloadKey)) weaponController.TryReload();
        }
    }
}
