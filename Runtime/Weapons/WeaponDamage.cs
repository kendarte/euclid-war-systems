using System;
using UnityEngine;
using UnityEngine.Events;

namespace EuclidWar.Systems.Weapons
{
    public interface IWeaponDamageReceiver
    {
        void ReceiveWeaponDamage(WeaponDamageInfo damageInfo);
    }

    [Serializable]
    public struct WeaponDamageInfo
    {
        public WeaponDefinition weapon;
        public GameObject source;
        public float damage;
        public Vector3 origin;
        public Vector3 point;
        public Vector3 normal;
        public Vector3 direction;
    }

    [Serializable]
    public class WeaponDefinitionEvent : UnityEvent<WeaponDefinition> { }

    [Serializable]
    public class WeaponAmmoEvent : UnityEvent<int, int> { }

    [Serializable]
    public class WeaponHitEvent : UnityEvent<WeaponDefinition, Vector3> { }
}
